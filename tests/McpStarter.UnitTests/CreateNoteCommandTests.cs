using McpStarter.Application.Notes;
using McpStarter.Application.Notes.Create;
using McpStarter.Domain.Notes;
using McpStarter.Infrastructure.Database;
using McpStarter.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace McpStarter.UnitTests;

public class CreateNoteCommandTests
{
    [Fact]
    public async Task Handle_ValidNote_PersistsAndNormalizesTags()
    {
        await using NotesDbContext context = TestDbContextFactory.Create();
        var handler = new CreateNoteCommandHandler(context, new FixedTimeProvider());

        Result<NoteDetail> result = await handler.Handle(
            new CreateNoteCommand("  Wiring MCP  ", "  Use stdio for desktop hosts.  ", ["  AI ", "ai", "MCP"]),
            CancellationToken.None);

        result.IsSuccess.ShouldBeTrue();
        result.Value.Title.ShouldBe("Wiring MCP");
        result.Value.Content.ShouldBe("Use stdio for desktop hosts.");
        result.Value.Tags.ShouldBe(["ai", "mcp"]);
        (await context.Notes.CountAsync()).ShouldBe(1);
    }

    [Fact]
    public async Task Handle_EmptyTitle_ReturnsValidationError()
    {
        await using NotesDbContext context = TestDbContextFactory.Create();
        var handler = new CreateNoteCommandHandler(context, new FixedTimeProvider());

        Result<NoteDetail> result = await handler.Handle(
            new CreateNoteCommand("   ", "content", null),
            CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Notes.EmptyTitle");
    }

    [Fact]
    public async Task Handle_TagTooLong_ReturnsValidationError()
    {
        await using NotesDbContext context = TestDbContextFactory.Create();
        var handler = new CreateNoteCommandHandler(context, new FixedTimeProvider());

        Result<NoteDetail> result = await handler.Handle(
            new CreateNoteCommand("Title", "content", [new string('x', Note.MaxTagLength + 1)]),
            CancellationToken.None);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("Notes.InvalidTag");
    }

    [Fact]
    public void Validator_TooManyTags_IsInvalid()
    {
        var validator = new CreateNoteCommandValidator();
        string[] tags = [.. Enumerable.Range(0, Note.MaxTags + 1).Select(i => $"tag{i}")];

        validator.Validate(new CreateNoteCommand("Title", "content", tags)).IsValid.ShouldBeFalse();
    }

    private sealed class FixedTimeProvider : IDateTimeProvider
    {
        public DateTime UtcNow => new(2026, 6, 1, 12, 0, 0, DateTimeKind.Utc);
    }
}
