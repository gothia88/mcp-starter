using Microsoft.Extensions.Logging.Abstractions;
using ModelContextProtocol.Client;
using Xunit;

namespace McpStarter.IntegrationTests;

/// <summary>
/// Boots the real server as a child process in stdio mode and talks to it with the
/// official MCP client — i.e. exactly what Claude Desktop / VS Code do. This is the
/// test that proves the handshake, tool schema generation and JSON-RPC wire format.
/// </summary>
public sealed class McpServerFixture : IAsyncLifetime
{
    private readonly string _databasePath =
        Path.Combine(Path.GetTempPath(), $"mcp-it-{Guid.NewGuid():N}.db");

    public McpClient Client { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        var transport = new StdioClientTransport(
            new StdioClientTransportOptions
            {
                Command = LocateDotnet(),
                Arguments = [LocateServerDll(), "--stdio"],
                Name = "McpStarter.IntegrationTests",
                InheritEnvironmentVariables = true,
                EnvironmentVariables = new Dictionary<string, string?>
                {
                    ["ConnectionStrings__Database"] = $"Data Source={_databasePath}",
                    ["Logging__LogLevel__Default"] = "Warning",
                },
                ShutdownTimeout = TimeSpan.FromSeconds(10),
            },
            NullLoggerFactory.Instance);

        Client = await McpClient.CreateAsync(transport, loggerFactory: NullLoggerFactory.Instance);
    }

    public async Task DisposeAsync()
    {
        if (Client is not null)
        {
            await Client.DisposeAsync();
        }

        foreach (string path in new[] { _databasePath, _databasePath + "-shm", _databasePath + "-wal" })
        {
            try
            {
                File.Delete(path);
            }
            catch (IOException)
            {
            }
        }
    }

    private static string LocateDotnet()
    {
        string? root = Environment.GetEnvironmentVariable("DOTNET_ROOT");

        if (!string.IsNullOrWhiteSpace(root))
        {
            string candidate = Path.Combine(root, OperatingSystem.IsWindows() ? "dotnet.exe" : "dotnet");

            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        return "dotnet";
    }

    private static string LocateServerDll()
    {
        string? directory = AppContext.BaseDirectory;

        while (directory is not null && !File.Exists(Path.Combine(directory, "McpStarter.slnx")))
        {
            directory = Directory.GetParent(directory)?.FullName;
        }

        if (directory is not null)
        {
#if DEBUG
            const string configuration = "Debug";
#else
            const string configuration = "Release";
#endif
            string candidate = Path.Combine(
                directory, "src", "Server", "bin", configuration, "net10.0", "McpStarter.Server.dll");

            if (File.Exists(candidate))
            {
                return candidate;
            }
        }

        string local = Path.Combine(AppContext.BaseDirectory, "McpStarter.Server.dll");

        if (File.Exists(local))
        {
            return local;
        }

        throw new FileNotFoundException("Could not locate McpStarter.Server.dll. Build the solution first.");
    }
}

[CollectionDefinition(Name)]
public sealed class McpServerCollection : ICollectionFixture<McpServerFixture>
{
    public const string Name = "McpServer";
}
