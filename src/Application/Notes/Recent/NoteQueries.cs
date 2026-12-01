using McpStarter.Application.Abstractions.Data;
using McpStarter.Application.Abstractions.Messaging;
using McpStarter.Domain.Notes;
using McpStarter.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace McpStarter.Application.Notes.Recent;

public sealed record ListRecentNotesQuery(int Limit = 10) : IQuery<IReadOnlyList<NoteSummary>>;

internal sealed class ListRecentNotesQueryHandler(INotesDbContext context)
    : IQueryHandler<ListRecentNotesQuery, IReadOnlyList<NoteSummary>>
{
    public async Task<Result<IReadOnlyList<NoteSummary>>> Handle(
        ListRecentNotesQuery query,
        CancellationToken cancellationToken)
    {
        int limit = Math.Clamp(query.Limit, 1, 50);

        List<Note> notes = await context.Notes
            .AsNoTracking()
            .OrderByDescending(note => note.UpdatedAtUtc)
            .Take(limit)
            .ToListAsync(cancellationToken);

        IReadOnlyList<NoteSummary> summaries = [.. notes.Select(NoteDetail.ToSummary)];

        return Result.Success(summaries);
    }
}

public sealed record ListTagsQuery : IQuery<IReadOnlyList<TagCount>>;

internal sealed class ListTagsQueryHandler(INotesDbContext context)
    : IQueryHandler<ListTagsQuery, IReadOnlyList<TagCount>>
{
    public async Task<Result<IReadOnlyList<TagCount>>> Handle(
        ListTagsQuery query,
        CancellationToken cancellationToken)
    {
        List<Note> notes = await context.Notes
            .AsNoTracking()
            .Select(note => new Note { Tags = note.Tags })
            .ToListAsync(cancellationToken);

        IReadOnlyList<TagCount> tags =
        [
            .. notes
                .SelectMany(note => note.Tags)
                .GroupBy(tag => tag, StringComparer.OrdinalIgnoreCase)
                .Select(group => new TagCount(group.Key, group.Count()))
                .OrderByDescending(tag => tag.Count)
                .ThenBy(tag => tag.Tag, StringComparer.OrdinalIgnoreCase)
        ];

        return Result.Success(tags);
    }
}
