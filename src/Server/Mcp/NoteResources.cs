using System.ComponentModel;
using System.Text;
using McpStarter.Application.Abstractions.Messaging;
using McpStarter.Application.Notes;
using McpStarter.Application.Notes.Get;
using McpStarter.Application.Notes.Recent;
using ModelContextProtocol.Server;

namespace McpStarter.Server.Mcp;

/// <summary>
/// MCP resources = read-only content an agent (or a human) can attach to context.
/// Resources are addressed by URI, which makes them linkable and cacheable in a way
/// tools are not.
/// </summary>
[McpServerResourceType]
public sealed class NoteResources(
    IQueryHandler<GetNoteQuery, NoteDetail> get,
    IQueryHandler<ListRecentNotesQuery, IReadOnlyList<NoteSummary>> recent)
{
    [McpServerResource(
        UriTemplate = "notes://note/{noteId}",
        Name = "note",
        Title = "A knowledge-base note",
        MimeType = "text/markdown")]
    [Description("The full markdown content of one note, addressed by its id.")]
    public async Task<string> ReadNoteAsync(
        [Description("The note id (GUID).")] string noteId,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(noteId, out Guid id))
        {
            return $"# Invalid note id\n\n'{noteId}' is not a valid GUID.";
        }

        var result = await get.Handle(new GetNoteQuery(id), cancellationToken);

        if (result.IsFailure)
        {
            return $"# Note not found\n\n{result.Error.Description}";
        }

        NoteDetail note = result.Value;
        var builder = new StringBuilder();

        builder.Append("# ").AppendLine(note.Title);
        builder.AppendLine();
        builder.AppendLine(note.Content);
        builder.AppendLine();
        builder.Append("- **id**: `").Append(note.Id).AppendLine("`");
        builder.Append("- **tags**: ").AppendLine(note.Tags.Count == 0 ? "(none)" : string.Join(", ", note.Tags));
        builder.Append("- **updated**: ").Append(note.UpdatedAtUtc.ToString("u"));

        return builder.ToString();
    }

    [McpServerResource(
        UriTemplate = "notes://recent",
        Name = "recent-notes",
        Title = "Recently updated notes",
        MimeType = "text/markdown")]
    [Description("A markdown index of the most recently updated notes.")]
    public async Task<string> ReadRecentAsync(CancellationToken cancellationToken)
    {
        var result = await recent.Handle(new ListRecentNotesQuery(20), cancellationToken);

        if (result.IsFailure)
        {
            return $"# Error\n\n{result.Error.Description}";
        }

        var builder = new StringBuilder("# Recent notes\n\n");

        foreach (NoteSummary note in result.Value)
        {
            builder.Append("- `").Append(note.Id).Append("` — **").Append(note.Title).Append("** (")
                .Append(note.UpdatedAtUtc.ToString("u")).Append(')');
            if (note.Tags.Count > 0)
            {
                builder.Append(" · ").Append(string.Join(", ", note.Tags));
            }
            builder.AppendLine();
        }

        return builder.ToString();
    }
}
