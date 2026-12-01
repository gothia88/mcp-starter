using System.ComponentModel;
using McpStarter.Application.Abstractions.Messaging;
using McpStarter.Application.Notes;
using McpStarter.Application.Notes.Get;
using Microsoft.Extensions.AI;
using ModelContextProtocol.Server;

namespace McpStarter.Server.Mcp;

/// <summary>
/// MCP prompts = reusable, parameterized prompt templates the user can invoke from
/// the client UI (e.g. a slash command). Unlike tools, they are chosen by the human,
/// not the model.
/// </summary>
[McpServerPromptType]
public sealed class NotePrompts(IQueryHandler<GetNoteQuery, NoteDetail> get)
{
    [McpServerPrompt(Name = "summarize_note", Title = "Summarize a note")]
    [Description("Produce a prompt that asks the model to summarize a note and extract action items.")]
    public async Task<ChatMessage> SummarizeNoteAsync(
        [Description("The note id (GUID) to summarize.")] string noteId,
        CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(noteId, out Guid id))
        {
            return new ChatMessage(ChatRole.User, $"The note id '{noteId}' is not a valid GUID.");
        }

        var result = await get.Handle(new GetNoteQuery(id), cancellationToken);

        if (result.IsFailure)
        {
            return new ChatMessage(ChatRole.User, $"The note '{noteId}' could not be found.");
        }

        NoteDetail note = result.Value;

        return new ChatMessage(
            ChatRole.User,
            $"Summarize the following note in three bullet points, then list any action items.\n\n" +
            $"Title: {note.Title}\nTags: {(note.Tags.Count == 0 ? "none" : string.Join(", ", note.Tags))}\n\n" +
            $"{note.Content}");
    }
}
