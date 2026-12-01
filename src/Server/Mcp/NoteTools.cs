using System.ComponentModel;
using McpStarter.Application.Abstractions.Messaging;
using McpStarter.Application.Notes;
using McpStarter.Application.Notes.Create;
using McpStarter.Application.Notes.Get;
using McpStarter.Application.Notes.Recent;
using McpStarter.Application.Notes.Search;
using ModelContextProtocol.Server;

namespace McpStarter.Server.Mcp;

/// <summary>
/// MCP tools = the verbs an agent can call. Keep them thin: validate/parse input,
/// delegate to an Application use case, and return data an LLM can read.
///
/// Tool descriptions matter more than the code: the model chooses tools purely from
/// the name + description + schema, so write them for a reader who cannot see the DB.
/// </summary>
[McpServerToolType]
public sealed class NoteTools(
    IQueryHandler<SearchNotesQuery, IReadOnlyList<NoteSummary>> search,
    IQueryHandler<GetNoteQuery, NoteDetail> get,
    ICommandHandler<CreateNoteCommand, NoteDetail> create,
    IQueryHandler<ListRecentNotesQuery, IReadOnlyList<NoteSummary>> recent,
    IQueryHandler<ListTagsQuery, IReadOnlyList<TagCount>> tags)
{
    [McpServerTool(Name = "search_notes", ReadOnly = true, Idempotent = true)]
    [Description("Search the knowledge base for notes whose title or content contains the query. Use this first when you need information that might already be documented. Returns short previews; call get_note for the full text.")]
    public async Task<object> SearchNotesAsync(
        [Description("Free-text search term, e.g. 'refund' or 'deployment'. Leave empty to list the most recently updated notes.")] string? query = null,
        [Description("Optional tag filter, e.g. 'policy' or 'devops'.")] string? tag = null,
        [Description("Maximum number of results (1-50). Defaults to 10.")] int limit = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await search.Handle(new SearchNotesQuery(query, tag, limit), cancellationToken);
        return result.IsSuccess ? result.Value : new { error = result.Error.Description };
    }

    [McpServerTool(Name = "get_note", ReadOnly = true, Idempotent = true)]
    [Description("Get the full content of a single note by its id. Use the id returned by search_notes.")]
    public async Task<object> GetNoteAsync(
        [Description("The note id (GUID), as returned by search_notes.")] string noteId,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(noteId, out Guid id))
        {
            return new { error = $"'{noteId}' is not a valid note id. Use the id returned by search_notes." };
        }

        var result = await get.Handle(new GetNoteQuery(id), cancellationToken);
        return result.IsSuccess ? result.Value : new { error = result.Error.Description };
    }

    [McpServerTool(Name = "create_note", Destructive = false, Idempotent = false)]
    [Description("Create a new note in the knowledge base. Use this to persist a finding, summary or decision so it can be found later. Returns the created note including its new id.")]
    public async Task<object> CreateNoteAsync(
        [Description("Short, descriptive title (max 200 characters).")] string title,
        [Description("Full note content in plain text or markdown (max 20000 characters).")] string content,
        [Description("Optional tags, lower-case, e.g. ['research','ai'].")] string[]? tags = null,
        CancellationToken cancellationToken = default)
    {
        var result = await create.Handle(
            new CreateNoteCommand(title, content, tags),
            cancellationToken);

        return result.IsSuccess ? result.Value : new { error = result.Error.Description };
    }

    [McpServerTool(Name = "list_recent_notes", ReadOnly = true, Idempotent = true)]
    [Description("List the most recently updated notes. Useful for orientation when you do not yet know what to search for.")]
    public async Task<object> ListRecentNotesAsync(
        [Description("How many notes to return (1-50). Defaults to 10.")] int limit = 10,
        CancellationToken cancellationToken = default)
    {
        var result = await recent.Handle(new ListRecentNotesQuery(limit), cancellationToken);
        return result.IsSuccess ? result.Value : new { error = result.Error.Description };
    }

    [McpServerTool(Name = "list_tags", ReadOnly = true, Idempotent = true)]
    [Description("List all tags in the knowledge base with how many notes use each. Use this to discover valid values for the tag filter of search_notes.")]
    public async Task<object> ListTagsAsync(CancellationToken cancellationToken = default)
    {
        var result = await tags.Handle(new ListTagsQuery(), cancellationToken);
        return result.IsSuccess ? result.Value : new { error = result.Error.Description };
    }
}
