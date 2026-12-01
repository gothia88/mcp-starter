using ModelContextProtocol.Client;
using ModelContextProtocol.Protocol;
using Shouldly;
using Xunit;

namespace McpStarter.IntegrationTests;

[Collection(McpServerCollection.Name)]
public class McpProtocolTests(McpServerFixture fixture)
{
    private const string RefundNoteId = "11111111-1111-1111-1111-111111111111";

    private McpClient Client => fixture.Client;

    [Fact]
    public async Task ListTools_ExposesTheNotesVerbs()
    {
        IList<McpClientTool> tools = await Client.ListToolsAsync();

        string[] names = [.. tools.Select(tool => tool.Name)];

        names.ShouldContain("search_notes");
        names.ShouldContain("get_note");
        names.ShouldContain("create_note");
        names.ShouldContain("list_recent_notes");
        names.ShouldContain("list_tags");

        McpClientTool search = tools.Single(tool => tool.Name == "search_notes");
        search.Description.ShouldNotBeNullOrWhiteSpace();
        search.JsonSchema.ValueKind.ShouldBe(System.Text.Json.JsonValueKind.Object);
    }

    [Fact]
    public async Task SearchNotes_FindsTheSeededNote()
    {
        CallToolResult result = await Client.CallToolAsync(
            "search_notes",
            new Dictionary<string, object?> { ["query"] = "refund" });

        result.IsError.ShouldNotBe(true);
        Text(result).ShouldContain("Refund policy");
    }

    [Fact]
    public async Task GetNote_ReturnsFullContent()
    {
        CallToolResult result = await Client.CallToolAsync(
            "get_note",
            new Dictionary<string, object?> { ["noteId"] = RefundNoteId });

        result.IsError.ShouldNotBe(true);
        Text(result).ShouldContain("five business days");
    }

    [Fact]
    public async Task GetNote_InvalidId_ReturnsFriendlyError()
    {
        CallToolResult result = await Client.CallToolAsync(
            "get_note",
            new Dictionary<string, object?> { ["noteId"] = "not-a-guid" });

        Text(result).ShouldContain("not a valid note id");
    }

    [Fact]
    public async Task CreateNote_ThenSearch_FindsIt()
    {
        CallToolResult created = await Client.CallToolAsync(
            "create_note",
            new Dictionary<string, object?>
            {
                ["title"] = "Created over MCP",
                ["content"] = "This note was written by an MCP client during an integration test.",
                ["tags"] = new[] { "test", "mcp" },
            });

        created.IsError.ShouldNotBe(true);
        Text(created).ShouldContain("Created over MCP");

        CallToolResult found = await Client.CallToolAsync(
            "search_notes",
            new Dictionary<string, object?> { ["query"] = "Created over MCP" });

        Text(found).ShouldContain("Created over MCP");
    }

    [Fact]
    public async Task ReadResource_Recent_ReturnsMarkdownIndex()
    {
        ReadResourceResult result = await Client.ReadResourceAsync("notes://recent");

        string markdown = string.Join('\n', result.Contents
            .OfType<TextResourceContents>()
            .Select(content => content.Text));

        markdown.ShouldContain("# Recent notes");
        markdown.ShouldContain("Refund policy");
    }

    [Fact]
    public async Task ReadResource_TemplatedNote_ReturnsNoteMarkdown()
    {
        ReadResourceResult result = await Client.ReadResourceAsync($"notes://note/{RefundNoteId}");

        string markdown = string.Join('\n', result.Contents
            .OfType<TextResourceContents>()
            .Select(content => content.Text));

        markdown.ShouldContain("# Refund policy");
        markdown.ShouldContain("five business days");
        markdown.ShouldContain("**tags**: support, policy");
    }

    [Fact]
    public async Task GetPrompt_SummarizeNote_ReturnsPromptWithContent()
    {
        GetPromptResult result = await Client.GetPromptAsync(
            "summarize_note",
            new Dictionary<string, object?> { ["noteId"] = RefundNoteId });

        result.Messages.ShouldNotBeEmpty();

        string prompt = string.Join('\n', result.Messages
            .Select(message => message.Content)
            .OfType<TextContentBlock>()
            .Select(block => block.Text));

        prompt.ShouldContain("Refund policy");
        prompt.ShouldContain("action items");
    }

    private static string Text(CallToolResult result) =>
        string.Join('\n', result.Content.OfType<TextContentBlock>().Select(block => block.Text));
}
