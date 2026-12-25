# McpStarter — Programmer's Guide

> Part of a six-project .NET 10 starter suite: **MicroserviceStarter**, **RagStarter**, **BlockchainStarter**, **McpStarter**, **TunnelStarter**, **FileStudioStarter**.
> This copy is self-contained (project chapter first, shared conventions after) so it travels with the repository.

**Path:** `D:\McpStarter` · **Type:** MCP server (stdio + Streamable HTTP) ·
**Ports:** HTTP `:5095` (`/mcp`) · **Infra:** none (SQLite)

Use it when AI clients need to **use** your system: Claude Desktop, VS Code/Copilot,
Cursor, or a hosted agent. It exposes a notes knowledge base through the Model Context
Protocol — tools, resources and prompts — over both transports from one codebase.

---

## 1. Solution map

```
src/
  SharedKernel/     Result/Error, Entity, IDateTimeProvider
  Domain/           Note (tag normalisation, limits), NoteErrors
  Application/      Notes/{Search,Get,Create,Recent} — CQRS slices + validators
                    Abstractions: INotesDbContext, messaging, decorators
  Infrastructure/   EF Core 10 + SQLite, InitialCreate migration, seed data,
                    design-time factory, DB path resolution
  Server/           Program.cs (transport switch) + Mcp/{NoteTools,NoteResources,NotePrompts}
tests/              Unit (8) · Architecture (4) · Integration (8, real stdio client)
```

**Dependency flow:** `Server → Infrastructure → Application → Domain → SharedKernel`.

**The rule that matters:** only `Server` references `ModelContextProtocol`. Domain and
Application stay transport-agnostic, so the same use cases can later serve HTTP, gRPC or a
CLI. An architecture test fails the build if the SDK leaks inward.

---

## 2. Transports and request flow

One `Program.cs`, two hosts, chosen by an argument:

| Mode | Entry point | Transport | Who uses it |
|---|---|---|---|
| stdio | `--stdio` | stdin/stdout JSON-RPC | Claude Desktop, VS Code, Cursor, local agents |
| HTTP | default | Streamable HTTP at `/mcp` | hosted servers, remote/multi-client |

```
MCP client
  └─ JSON-RPC  ──►  NoteTools.SearchNotesAsync     ([McpServerTool] auto-discovered)
                       └─ IQueryHandler<SearchNotesQuery, …>
                            └─ EF Core / SQLite
                       ◄── IReadOnlyList<NoteSummary>
  ◄── tool result (JSON)
```

Discovery is convention-based: `AddMcpServer().WithToolsFromAssembly()` scans for
`[McpServerToolType]` classes, so **adding a tool needs no DI registration**.

### The three primitives, all demonstrated

| Kind | Triggered by | Examples here |
|---|---|---|
| **Tools** | the model | `search_notes`, `get_note`, `create_note`, `list_recent_notes`, `list_tags` |
| **Resources** | the client (attached as context) | `notes://recent`, `notes://note/{noteId}` |
| **Prompts** | the human (slash command) | `summarize_note(noteId)` |

---

## 3. Configuration

| Key | Default | Notes |
|---|---|---|
| `ConnectionStrings__Database` | `%LOCALAPPDATA%\McpStarter\notes.db` | absolute on purpose — see §8 gotcha #2 |
| `Urls` | `http://localhost:5095` | HTTP mode only |
| `Logging__LogLevel__Default` | `Information` | always written to **stderr** |
| `--stdio` | — | switches transport |

Client-side configs (`env` values use the double-underscore form).

**Claude Desktop** — `%APPDATA%\Claude\claude_desktop_config.json`:

```json
{
  "mcpServers": {
    "notes": {
      "command": "D:\\dotnet\\dotnet.exe",
      "args": ["D:\\McpStarter\\src\\Server\\bin\\Debug\\net10.0\\McpStarter.Server.dll", "--stdio"]
    }
  }
}
```

**VS Code / Copilot** — `.vscode/mcp.json` ships in the repo:

```json
{
  "servers": {
    "notes": {
      "type": "stdio",
      "command": "dotnet",
      "args": ["run", "--project", "${workspaceFolder}/src/Server", "--", "--stdio"]
    }
  }
}
```

---

## 4. Run

```powershell
cd D:\McpStarter

& 'D:\dotnet\dotnet.exe' run --project src/Server -- --stdio   # stdio (for desktop clients)
& 'D:\dotnet\dotnet.exe' run --project src/Server              # HTTP :5095
```

- HTTP root: `GET http://localhost:5095/` (usage text)
- Health: `GET http://localhost:5095/health`
- MCP endpoint: `POST http://localhost:5095/mcp` (Streamable HTTP)

Verify the wire protocol by hand:

```powershell
curl.exe -i -X POST http://localhost:5095/mcp `
  -H "Content-Type: application/json" `
  -H "Accept: application/json, text/event-stream" `
  --data-binary '@init.json'
```

`init.json` = `{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-06-18","capabilities":{},"clientInfo":{"name":"curl","version":"1"}}}`

A correct response is `200` + `text/event-stream` + `capabilities: {logging, prompts, resources, tools}`.

The database is created and seeded (three sample notes) on first start.

---

## 5. Extending it

**New tool** — add a method to `NoteTools`, or a new `[McpServerToolType]` class anywhere in
`Server`. No registration step.

```csharp
[McpServerTool(Name = "delete_note", Destructive = true, Idempotent = true)]
[Description("Permanently delete a note. Only use when the user explicitly asks.")]
public async Task<object> DeleteNoteAsync(
    [Description("The note id (GUID).")] string noteId,
    CancellationToken cancellationToken = default)
{
    // delegate to an Application use case
}
```

**New resource** — add to `NoteResources` with a RFC-6570 template (`notes://tag/{tag}`).
**New prompt** — add to `NotePrompts`; return a `ChatMessage`.

### How to write a tool an agent will actually use

1. The method `[Description]` is the **only** thing the model sees before choosing. Write
   it for a reader who cannot see your database, and say *when* to use it.
2. Put `[Description]` on every parameter — it becomes the JSON schema.
3. Set `ReadOnly` / `Destructive` / `Idempotent`; clients show confirmation prompts from them.
4. Return **errors as data** (`new { error = "…" }`) instead of throwing. A model recovers
   from a readable message; a failed JSON-RPC call usually ends the turn.
5. Keep tools thin: parse input → call an Application handler → return a serialisable DTO.

---

## 6. Tests

```powershell
& 'D:\dotnet\dotnet.exe' test        # 20 tests, no Docker, no model, no network
```

- **Unit (8):** creation, tag normalisation, validation, search (title/content/tag/limit/order).
- **Architecture (4):** layer rules + *inner layers must not reference `ModelContextProtocol`*.
- **Integration (8):** the fixture launches `McpStarter.Server --stdio` as a child process and
  drives it with the official `McpClient` — `tools/list`, four tool calls, two resources, one prompt.

> That integration fixture is the template for testing any MCP server: locate the built DLL,
> spawn it with `--stdio`, pass `ConnectionStrings__Database` via `EnvironmentVariables`, and
> assert on `CallToolResult.Content`.

---

## 7. Known limits / next steps

1. **HTTP `/mcp` is unauthenticated.** Add `AddMcp()` authentication (shipped in
   `ModelContextProtocol.AspNetCore`) or front it with your gateway before exposing it.
2. **No update/delete tools** — deliberate; destructive verbs need a product decision.
3. **Search is SQL `LIKE` + in-memory tag filter.** For real corpora use SQLite FTS5, or
   reuse RagStarter's `IDocumentRetriever` — the tool signature does not change.
4. **No pagination** beyond `limit`; **no resource subscriptions** (supported by the SDK, not wired).
5. **stdio is single-client** — one process per client, so a shared DB means concurrent writers
   (SQLite serialises them; fine for light use, not for a team).
6. **No server instructions / custom `serverInfo`** — defaults come from the assembly name.

---

## 8. The shared architecture

All six use the same five layers and the same dependency rule:

```
Web / Api  →  Infrastructure  →  Application  →  Domain  →  SharedKernel
```

Dependencies **only** point inward. This is not a suggestion: each project has an
architecture test that fails the build if someone violates it.

### What lives where

| Layer | Contains | Must NOT contain |
|---|---|---|
| `SharedKernel` | `Result`, `Error`, `ValidationError`, `Entity`, `IDateTimeProvider` | anything else |
| `Domain` | entities, value objects, domain errors, pure algorithms, domain events | EF Core, HTTP, DI, logging |
| `Application` | use cases (vertical slices), abstractions (`I*`), validators, decorators | EF Core queries against provider types, HTTP, SDKs |
| `Infrastructure` | EF Core `DbContext`, external clients, provider SDKs, background services | business rules |
| `Api` / `Web` | endpoints, DI wiring, middleware, UI | business rules |

### The `Result` pattern (read this first)

No exceptions for expected failures. Every use case returns `Result` or `Result<T>`:

```csharp
Result<Product> result = await handler.Handle(command, cancellationToken);

if (result.IsFailure)
{
    // result.Error.Code / .Description / .Type
}

var product = result.Value; // throws if the result is a failure
```

`Error.Type` maps directly to HTTP in `CustomResults.Problem`:

| `ErrorType` | HTTP |
|---|---|
| `Validation`, `Problem` | 400 |
| `NotFound` | 404 |
| `Conflict` | 409 |
| `Failure` | 500 |

`ValidationError` additionally serialises to a problem-details `errors` array.

### Vertical slices, not layers-in-folders

Every use case is one folder:

```
Application/Products/Create/
    CreateProductCommand.cs          ← the request (record)
    CreateProductCommandHandler.cs   ← the logic
    CreateProductCommandValidator.cs ← FluentValidation rules
```

Handlers are **auto-registered by Scrutor** — you never edit `DependencyInjection.cs`
when adding a use case. Every handler is wrapped, in order, with:

1. `ValidationDecorator` — runs validators, short-circuits into a `ValidationError`
2. `LoggingDecorator` — logs start/finish and failures

Registrations use `TryDecorate` (not `Decorate`) so an interface with **zero**
implementations does not crash startup at design time.

---

## 9. Shared conventions

| Topic | Convention |
|---|---|
| Use case naming | `<Verb><Noun>Command` / `<Verb><Noun>Query` |
| Handler visibility | `internal sealed class` + `InternalsVisibleTo` the test projects |
| Validation | FluentValidation in a separate `Validator` class, never in the handler |
| Errors | static `XxxErrors` class returning `Error.Xxx(...)` with a stable code like `Products.NotFound` |
| Time | inject `IDateTimeProvider`, never call `DateTime.UtcNow` directly |
| Endpoints | one `MapXxxEndpoints` static class per area, called from `Program.cs` |
| HTTP errors | `result.Match(Results.Ok, CustomResults.Problem)` — never hand-roll responses |
| Tests | one folder per concern: `UnitTests`, `ArchitectureTests`, `IntegrationTests` |

---

## 10. Toolchain: build it correctly

The machine has **.NET SDK 8.0.203 on `PATH`**, which cannot target `net10.0`.
The working SDK is installed at `D:\dotnet` (10.0.403).

Set these for every shell session:

```powershell
$env:DOTNET_ROOT='D:\dotnet'
$env:DOTNET_CLI_HOME='D:\dotnet-cli-home'
$env:NUGET_PACKAGES='D:\nuget-packages'
$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE='1'
$env:TMP='D:\dotnet-tmp'; $env:TEMP='D:\dotnet-tmp'
```

Then always invoke the explicit binary:

```powershell
& 'D:\dotnet\dotnet.exe' build <project>.slnx
& 'D:\dotnet\dotnet.exe' test <project>.slnx
& 'D:\dotnet\dotnet.exe' run --project src/Api
```

**EF Core tooling:** the globally installed `dotnet-ef` is **7.0.5** and cannot touch
EF Core 10 projects. RagStarter and BlockchainStarter ship a local manifest
(`dotnet-tools.json`) pinning `dotnet-ef` 10.0.9:

```powershell
& 'D:\dotnet\dotnet.exe' tool restore
& 'D:\dotnet\dotnet.exe' tool run dotnet-ef migrations add <Name> `
    --project src/Infrastructure --startup-project src/Api --output-dir Database/Migrations
```

**Packages:** all six use Central Package Management (`Directory.Packages.props`).
Add a version there once, then reference it by name only. Never put a version in a
`.csproj`.

---

## 11. Recipe: add a new feature (works in all six)

1. **Domain** — add the entity + a `XxxErrors` class (+ a domain event if other code cares).
2. **Infrastructure** — add `IEntityTypeConfiguration<T>` in `Database/Configurations`
   (or `Database/XxxConfiguration.cs` in MicroserviceStarter).
3. **Application** — create `Application/<Area>/<UseCase>/` with request, handler and
   validator. No DI edits: Scrutor finds it.
4. **Api** — add the endpoint to `Endpoints/<Area>Endpoints.cs` and confirm
   `Map<Area>Endpoints()` is called in `Program.cs`.
5. **Migration** — `dotnet-ef migrations add <Name>` (see above). RagStarter and
   BlockchainStarter apply migrations on startup.
6. **Tests** — unit test for the handler + validator, integration test for the HTTP
   round-trip. The architecture tests need no changes and will catch layering mistakes.
7. **Docs** — update `requests.http` and the project `README.md`.

> Rule of thumb: if you find yourself editing `DependencyInjection.cs` for a normal
> use case, something is off — only new *infrastructure* belongs there.

---

## 12. Gotchas we already hit (save yourself the debugging)

| # | Symptom | Cause / fix |
|---|---|---|
| 1 | `NETSDK1045: does not support net10.0` | You used the system `dotnet` 8.0.203. Use `D:\dotnet\dotnet.exe`. |
| 2 | `NU1605: detected package downgrade` | A transitive package needs a newer `Microsoft.Extensions.*`. Bump the pin in `Directory.Packages.props`. |
| 3 | `Could not find registered services for ICommandHandler<TCommand>` at `dotnet ef` time | Scrutor `Decorate` throws when an interface has zero implementations. Use `TryDecorate`. |
| 4 | Integration tests silently use the wrong provider/connection | Config read at registration time is too early for `WebApplicationFactory`. Read config **inside** the factory lambda. |
| 5 | Hashes change after saving to SQLite | SQLite returns `DateTimeKind.Unspecified`; `"O"` format then drops the `Z`. Normalize with `DateTime.SpecifyKind(x, DateTimeKind.Utc)`. |
| 6 | `Block #0 Hash or Proof-of-Work is invalid` after reload | Same as #5, or transaction order lost. Persist an explicit `PositionInBlock` and sort by it. |
| 7 | SSE test fails on a phrase that is clearly present | Tokens stream separately; parse the `data:` frames and concatenate `Delta` texts. |
| 8 | `HybridCache` throws when a cached factory returns `null` | It does not cache nulls. Catch `InvalidOperationException` and return `default`. |
| 9 | Health check for RabbitMQ won't compile | `AspNetCore.HealthChecks.Rabbitmq` 9.x takes a connection factory, and RabbitMQ.Client 7 is async (`CreateConnectionAsync`). |
| 10 | `AddRabbitMQ`/versioning build errors | MassTransit 9 and `Asp.Versioning` 10 changed APIs (`Asp.Versioning.Builder`). Copy the working calls from the project. |

---

