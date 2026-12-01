using McpStarter.Infrastructure.Database;
using Microsoft.EntityFrameworkCore;

namespace McpStarter.UnitTests;

internal static class TestDbContextFactory
{
    public static NotesDbContext Create()
    {
        var options = new DbContextOptionsBuilder<NotesDbContext>()
            .UseInMemoryDatabase($"mcp-tests-{Guid.NewGuid()}")
            .Options;

        return new NotesDbContext(options);
    }
}
