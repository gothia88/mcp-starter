using McpStarter.Application.Abstractions.Data;
using McpStarter.Infrastructure.Database;
using McpStarter.SharedKernel;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace McpStarter.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Read lazily so hosts/tests can override configuration after registration.
        services.AddDbContext<NotesDbContext>(options =>
            options.UseSqlite(ResolveConnectionString(configuration)));

        services.AddScoped<INotesDbContext>(provider =>
            provider.GetRequiredService<NotesDbContext>());

        services.AddSingleton<IDateTimeProvider, DateTimeProvider>();

        return services;
    }

    /// <summary>
    /// Without an explicit connection string the database lives under LocalApplicationData.
    /// A relative "Data Source=notes.db" would resolve against the *client's* working
    /// directory, so the same server would silently use different databases depending on
    /// who launched it (desktop client, `dotnet run`, IDE, CI).
    /// </summary>
    private static string ResolveConnectionString(IConfiguration configuration)
    {
        string? configured = configuration.GetConnectionString("Database");

        if (!string.IsNullOrWhiteSpace(configured))
        {
            return configured;
        }

        string appData = Environment.GetFolderPath(
            Environment.SpecialFolder.LocalApplicationData,
            Environment.SpecialFolderOption.Create);

        string directory = Path.Combine(appData, "McpStarter");
        Directory.CreateDirectory(directory);

        return $"Data Source={Path.Combine(directory, "notes.db")}";
    }
}
