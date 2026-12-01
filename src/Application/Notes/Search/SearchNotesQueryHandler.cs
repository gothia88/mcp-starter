using McpStarter.Application.Abstractions.Data;
using McpStarter.Application.Abstractions.Messaging;
using McpStarter.Domain.Notes;
using McpStarter.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace McpStarter.Application.Notes.Search;

internal sealed class SearchNotesQueryHandler(INotesDbContext context)
    : IQueryHandler<SearchNotesQuery, IReadOnlyList<NoteSummary>>
{
    private const int CandidateLimit = 500;

    public async Task<Result<IReadOnlyList<NoteSummary>>> Handle(
        SearchNotesQuery query,
        CancellationToken cancellationToken)
    {
        int limit = Math.Clamp(query.Limit, 1, 100);
        string? text = string.IsNullOrWhiteSpace(query.Query) ? null : query.Query.Trim();
        string? tag = string.IsNullOrWhiteSpace(query.Tag) ? null : query.Tag.Trim().ToLowerInvariant();

        IQueryable<Note> notes = context.Notes.AsNoTracking();

        if (text is not null)
        {
            string pattern = $"%{text}%";
            notes = notes.Where(note =>
                EF.Functions.Like(note.Title, pattern) ||
                EF.Functions.Like(note.Content, pattern));
        }

        List<Note> candidates = await notes
            .OrderByDescending(note => note.UpdatedAtUtc)
            .Take(CandidateLimit)
            .ToListAsync(cancellationToken);

        IEnumerable<Note> filtered = candidates;

        if (tag is not null)
        {
            filtered = filtered.Where(note =>
                note.Tags.Any(noteTag => string.Equals(noteTag, tag, StringComparison.OrdinalIgnoreCase)));
        }

        if (text is not null)
        {
            // Title matches rank above content-only matches.
            filtered = filtered
                .OrderByDescending(note => note.Title.Contains(text, StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(note => note.UpdatedAtUtc);
        }

        IReadOnlyList<NoteSummary> results = [.. filtered.Take(limit).Select(NoteDetail.ToSummary)];

        return Result.Success(results);
    }
}
