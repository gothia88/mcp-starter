using McpStarter.Application;
using McpStarter.Infrastructure;
using McpStarter.Infrastructure.Database;
using McpStarter.Server.Mcp;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;

// Two transports, one codebase:
//   dotnet run -- --stdio     -> stdio (Claude Desktop, VS Code, any local agent host)
//   dotnet run                -> Streamable HTTP at /mcp (hosted / multi-client)
bool useStdio = args.Any(argument =>
    argument.Equals("--stdio", StringComparison.OrdinalIgnoreCase) ||
    argument.Equals("--transport=stdio", StringComparison.OrdinalIgnoreCase));

if (useStdio)
{
    await RunStdioAsync(args);
}
else
{
    await RunHttpAsync(args);
}

static void ConfigureLogging(ILoggingBuilder logging)
{
    // CRITICAL: in stdio mode stdout is the JSON-RPC channel. A single stray
    // Console.WriteLine/WriteLine-style log corrupts the protocol stream. Send every
    // log line to stderr instead.
    logging.ClearProviders();
    logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
}

static void ConfigureMcp(IServiceCollection services, bool stdio)
{
    IMcpServerBuilder mcp = services
        .AddMcpServer()
        .WithToolsFromAssembly(typeof(NoteTools).Assembly)
        .WithResourcesFromAssembly(typeof(NoteResources).Assembly)
        .WithPromptsFromAssembly(typeof(NotePrompts).Assembly);

    if (stdio)
    {
        mcp.WithStdioServerTransport();
    }
    else
    {
        mcp.WithHttpTransport(_ => { });
    }
}

static async Task RunStdioAsync(string[] args)
{
    HostApplicationBuilder builder = Host.CreateApplicationBuilder(args);

    ConfigureLogging(builder.Logging);
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);
    ConfigureMcp(builder.Services, stdio: true);

    using IHost host = builder.Build();

    await DatabaseInitializer.InitializeAsync(host.Services);
    await host.RunAsync();
}

static async Task RunHttpAsync(string[] args)
{
    WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

    ConfigureLogging(builder.Logging);
    builder.Services.AddApplication();
    builder.Services.AddInfrastructure(builder.Configuration);
    ConfigureMcp(builder.Services, stdio: false);

    WebApplication app = builder.Build();

    await DatabaseInitializer.InitializeAsync(app.Services);

    app.MapMcp("/mcp");
    app.MapGet("/", () => Results.Text(
        "McpStarter — MCP server for a notes knowledge base.\n" +
        "MCP endpoint: POST /mcp (Streamable HTTP)\n" +
        "Stdio mode:   dotnet run -- --stdio\n",
        "text/plain"));
    app.MapGet("/health", () => Results.Ok(new { status = "ok" }));

    await app.RunAsync();
}

// Exposed so integration tests can reference the assembly.
public partial class Program;
