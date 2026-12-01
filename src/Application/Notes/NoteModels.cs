using McpStarter.Domain.Notes;
using McpStarter.SharedKernel;

namespace McpStarter.Application.Notes;

public sealed record NoteSummary(
    Guid Id,
    string Title,
    string Preview,
    IReadOnlyList<string> Tags,
    DateTime UpdatedAtUtc);

public sealed record NoteDetail(
    Guid Id,
    string Title,
    string Content,
    IReadOnlyList<string> Tags,
    DateTime CreatedAtUtc,
    DateTime UpdatedAtUtc)
{
    public static NoteDetail From(Note note) => new(
        note.Id,
        note.Title,
        note.Content,
        note.Tags,
        DateTime.SpecifyKind(note.CreatedAtUtc, DateTimeKind.Utc),
        DateTime.SpecifyKind(note.UpdatedAtUtc, DateTimeKind.Utc));

    public static NoteSummary ToSummary(Note note) => new(
        note.Id,
        note.Title,
        note.Content.Length <= 160 ? note.Content : string.Concat(note.Content.AsSpan(0, 157), "..."),
        note.Tags,
        DateTime.SpecifyKind(note.UpdatedAtUtc, DateTimeKind.Utc));
}

public sealed record TagCount(string Tag, int Count);
