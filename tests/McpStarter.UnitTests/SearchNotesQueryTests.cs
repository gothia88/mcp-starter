using McpStarter.Application.Notes;
using McpStarter.Application.Notes.Search;
using McpStarter.Domain.Notes;
using McpStarter.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Shouldly;
using Xunit;

namespace McpStarter.UnitTests;

public class SearchNotesQueryTests
{
    [Fact]
    public async Task Handle_MatchesTitleAndContent()
    {
        await using NotesDbContext context = await SeedAsync();
        var handler = new SearchNotesQueryHandler(context);

        var byTitle = await handler.Handle(new SearchNotesQuery("refund"), CancellationToken.None);
        var byContent = await handler.Handle(new SearchNotesQuery("business days"), CancellationToken.None);

        byTitle.Value.ShouldHaveSingleItem().Title.ShouldBe("Refund policy");
        byContent.Value.ShouldHaveSingleItem().Title.ShouldBe("Refund policy");
    }

    [Fact]
    public async Task Handle_TagFilter_ReturnsOnlyTaggedNotes()
    {
        await using NotesDbContext context = await SeedAsync();
        var handler = new SearchNotesQueryHandler(context);

        var result = await handler.Handle(new SearchNotesQuery(Tag: "devops"), CancellationToken.None);

        result.Value.ShouldHaveSingleItem().Title.ShouldBe("Deployment checklist");
    }

    [Fact]
    public async Task Handle_NoQuery_ReturnsMostRecentFirst()
    {
        await using NotesDbContext context = await SeedAsync();
        var handler = new SearchNotesQueryHandler(context);

        var result = await handler.Handle(new SearchNotesQuery(), CancellationToken.None);

        result.Value.Count.ShouldBe(3);
        result.Value[0].Title.ShouldBe("Newest note");
    }

    [Fact]
    public async Task Handle_Limit_IsRespected()
    {
        await using NotesDbContext context = await SeedAsync();
        var handler = new SearchNotesQueryHandler(context);

        var result = await handler.Handle(new SearchNotesQuery(Limit: 2), CancellationToken.None);

        result.Value.Count.ShouldBe(2);
    }

    private static async Task<NotesDbContext> SeedAsync()
    {
        NotesDbContext context = TestDbContextFactory.Create();

        context.Notes.AddRange(
            new Note
            {
                Id = Guid.NewGuid(),
                Title = "Refund policy",
                Content = "Refunds are processed within five business days.",
                Tags = ["support", "policy"],
                CreatedAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAtUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            },
            new Note
            {
                Id = Guid.NewGuid(),
                Title = "Deployment checklist",
                Content = "Run the tests, then deploy.",
                Tags = ["devops"],
                CreatedAtUtc = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAtUtc = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc),
            },
            new Note
            {
                Id = Guid.NewGuid(),
                Title = "Newest note",
                Content = "Most recently updated.",
                Tags = [],
                CreatedAtUtc = new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc),
                UpdatedAtUtc = new DateTime(2026, 1, 3, 0, 0, 0, DateTimeKind.Utc),
            });

        await context.SaveChangesAsync();
        return context;
    }
}
