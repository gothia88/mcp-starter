using McpStarter.Domain.Notes;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace McpStarter.Infrastructure.Database;

/// <summary>
/// Applies migrations and seeds a small sample corpus so the server is useful the
/// moment it starts (and so the MCP demo has something to search).
/// </summary>
public static class DatabaseInitializer
{
    public static async Task InitializeAsync(
        IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        await using AsyncServiceScope scope = services.CreateAsyncScope();

        NotesDbContext database = scope.ServiceProvider.GetRequiredService<NotesDbContext>();
        await database.Database.MigrateAsync(cancellationToken);

        if (await database.Notes.AnyAsync(cancellationToken))
        {
            return;
        }

        database.Notes.AddRange(
            new Note
            {
                Id = Guid.Parse("11111111-1111-1111-1111-111111111111"),
                Title = "Refund policy",
                Content =
                    "Refunds are processed within five business days of approval. " +
                    "Contact support if a refund takes longer. Digital goods are refundable " +
                    "within 14 days if they have not been used.",
                Tags = ["support", "policy"],
                CreatedAtUtc = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc),
                UpdatedAtUtc = new DateTime(2026, 1, 1, 9, 0, 0, DateTimeKind.Utc),
            },
            new Note
            {
                Id = Guid.Parse("22222222-2222-2222-2222-222222222222"),
                Title = "Deployment checklist",
                Content =
                    "1. Run the full test suite. 2. Build the release image. 3. Apply EF Core " +
                    "migrations as a job. 4. Deploy to staging and run smoke tests. 5. Promote to " +
                    "production during the change window.",
                Tags = ["devops", "release"],
                CreatedAtUtc = new DateTime(2026, 1, 2, 9, 0, 0, DateTimeKind.Utc),
                UpdatedAtUtc = new DateTime(2026, 1, 2, 9, 0, 0, DateTimeKind.Utc),
            },
            new Note
            {
                Id = Guid.Parse("33333333-3333-3333-3333-333333333333"),
                Title = "What is MCP?",
                Content =
                    "The Model Context Protocol is an open protocol that lets AI applications " +
                    "call external tools, read resources and use prompt templates. This server " +
                    "exposes notes over stdio (for desktop clients) and HTTP (for hosted clients).",
                Tags = ["ai", "mcp"],
                CreatedAtUtc = new DateTime(2026, 1, 3, 9, 0, 0, DateTimeKind.Utc),
                UpdatedAtUtc = new DateTime(2026, 1, 3, 9, 0, 0, DateTimeKind.Utc),
            });

        await database.SaveChangesAsync(cancellationToken);
    }
}
