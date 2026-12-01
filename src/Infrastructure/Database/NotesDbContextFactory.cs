using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace McpStarter.Infrastructure.Database;

/// <summary>
/// Design-time factory. Without this, <c>dotnet ef</c> would boot Program.cs, which
/// runs migrations and seeding — a chicken-and-egg problem when creating the first
/// migration. With it, the tools construct the context directly and never start the host.
/// </summary>
public sealed class NotesDbContextFactory : IDesignTimeDbContextFactory<NotesDbContext>
{
    public NotesDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<NotesDbContext>()
            .UseSqlite("Data Source=design-time.db")
            .Options;

        return new NotesDbContext(options);
    }
}
