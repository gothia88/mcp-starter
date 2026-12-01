# McpStarter — .NET 10 MCP Server Starter

A production-shaped **Model Context Protocol** server in **.NET 10**, exposing a notes
knowledge base to AI clients: Claude Desktop, VS Code / Copilot, Cursor, or any agent host.

It ships **both transports from one codebase** — the thing every MCP project struggles with:

| Mode | Command | Used by |
|---|---|---|
| **stdio** | `dotnet run -- --stdio` | Claude Desktop, VS Code, Cursor, local agents |
| **Streamable HTTP** | `dotnet run` → `POST /mcp` | hosted servers, multi-client, remote agents |

Verified end-to-end with the official `ModelContextProtocol` 2.4.0 **client**: handshake,
tool discovery, tool calls, resources and prompts.

---

## Quick start

```powershell
cd D:\McpStarter
dotnet run --project src/Server -- --stdio     # speak MCP over stdin/stdout
dotnet run --project src/Server                # HTTP: http://localhost:5095/mcp
```

The database is created and seeded with three sample notes on first start.

### Connect Claude Desktop

Edit `%APPDATA%\Claude\claude_desktop_config.json`:

```json
{
  "mcpServers": {
    "notes": {
      "command": "D:\\dotnet\\dotnet.exe",
      "args": [
        "D:\\McpStarter\\src\\Server\\bin\\Debug\\net10.0\\McpStarter.Server.dll",
        "--stdio"
      ],
      "env": {
        "ConnectionStrings__Database": "Data Source=D:\\McpStarter\\notes.db"
      }
    }
  }
}
```

Restart Claude Desktop — the tools appear under the 🔌 icon.

### Connect VS Code / Copilot

A ready-made `.vscode/mcp.json` is included:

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

For HTTP instead:

```json
{
  "servers": {
    "notes": {
      "type": "http",
      "url": "http://localhost:5095/mcp"
    }
  }
}
```

---

## What it exposes

### Tools (model-chosen verbs)

| Tool | Arguments | Purpose |
|---|---|---|
| `search_notes` | `query?`, `tag?`, `limit?` | Free-text search over titles and content |
| `get_note` | `noteId` | Full note content by id |
| `create_note` | `title`, `content`, `tags?` | Persist a new note |
| `list_recent_notes` | `limit?` | Orientation when you don't know what to search for |
| `list_tags` | — | Discover valid tag filters |

### Resources (linkable, read-only context)

| URI | Returns |
|---|---|
| `notes://recent` | Markdown index of recently updated notes |
| `notes://note/{noteId}` | One note as markdown, with id/tags/timestamp |

### Prompts (human-invoked templates)

| Prompt | Arguments | Purpose |
|---|---|---|
| `summarize_note` | `noteId` | Builds a prompt that summarizes a note and extracts action items |

> **Tools vs resources vs prompts** — tools are chosen by the model, resources are
> attached as context by the client, prompts are triggered by the human (slash commands).
> Using all three, correctly, is what separates a real MCP server from a function wrapper.

---

## Architecture

```
src/
  SharedKernel/     Result/Error, Entity, IDateTimeProvider
  Domain/           Note, tag normalisation, NoteErrors
  Application/      Notes/{Search,Get,Create,Recent} — CQRS slices, validators, decorators
  Infrastructure/   EF Core 10 + SQLite, migrations, seed data, design-time factory
  Server/           Program.cs (stdio + HTTP) and Mcp/{NoteTools,NoteResources,NotePrompts}
tests/
  McpStarter.UnitTests           handlers + validators (EF InMemory)
  McpStarter.ArchitectureTests   layer rules + "only Server may reference the MCP SDK"
  McpStarter.IntegrationTests    real client ↔ real server over stdio
```

`Server → Infrastructure → Application → Domain → SharedKernel`

**The architectural rule that matters:** only `Server` references `ModelContextProtocol`.
Domain and Application stay transport-agnostic, so the same use cases can later be exposed
over HTTP, gRPC or a CLI. This is enforced by a failing architecture test.

### Request flow

```
MCP client (Claude / VS Code)
   └─ stdio JSON-RPC  ──►  NoteTools.SearchNotesAsync
                              └─ IQueryHandler<SearchNotesQuery, …>
                                   └─ EF Core / SQLite
                              ◄── IReadOnlyList<NoteSummary>  (serialised to JSON)
   ◄── tool result
```

---

## Add your own capability

**A tool** — add a method to `NoteTools` (or a new `[McpServerToolType]` class; the assembly
is scanned, no DI registration needed):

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

**A resource** — add to `NoteResources` with a URI template (`notes://tag/{tag}`).

**A prompt** — add to `NotePrompts`; return a `ChatMessage`.

Tips that decide whether an agent uses your tool correctly:

1. The `[Description]` on the **method** is what the model reads. Write it as if the reader
   cannot see your database.
2. Describe **when** to use it ("Use this first when…"), not just what it does.
3. Set `ReadOnly` / `Destructive` / `Idempotent` — clients use these for safety prompts.
4. Return **errors as data** (`new { error = … }`), not exceptions: agents recover far
   better from a readable message than from a failed JSON-RPC call.

---

## Configuration

| Key | Default | Notes |
|---|---|---|
| `ConnectionStrings__Database` | `%LOCALAPPDATA%\McpStarter\notes.db` | absolute by default, so every client sees the same data |
| `Urls` | `http://localhost:5095` | HTTP mode only |
| `Logging__LogLevel__Default` | `Information` | logs always go to **stderr** |
| `--stdio` | — | switches transport to stdio |

> The default is deliberately **not** `Data Source=notes.db`: a relative path resolves
> against the client's working directory, so Claude Desktop, `dotnet run` and CI would
> each silently get a different database.

---

## Tests

```powershell
dotnet test        # 20 tests, no Docker, no model, no network
```

- **Unit (8):** note creation, tag normalisation, validation, search (title/content/tag/limit/ordering)
- **Architecture (4):** layer boundaries + *inner layers must not reference MCP*
- **Integration (8):** spawns `McpStarter.Server --stdio` and drives it with `McpClient` —
  tools/list, four tool calls, both resources, and the prompt

---

## Production checklist

1. **Never write to stdout in stdio mode.** It is the JSON-RPC channel. Everything in this
   project already logs to stderr (`LogToStandardErrorThreshold`) — keep it that way.
   A stray `Console.WriteLine` breaks the connection in a way that is very hard to debug.
2. **HTTP is unauthenticated by default.** Add auth before exposing `/mcp`:
   `ModelContextProtocol.AspNetCore` ships `AddMcp()` authentication extensions, or put it
   behind your gateway. Stdio inherits the OS user's permissions instead.
3. **One database per client?** For stdio, each client process gets its own DB file unless
   you point them at a shared path. Decide deliberately.
4. **Audit writes.** `create_note` is a mutation — log who called it and keep the note ids.
5. **Rate limit** expensive tools and cap result sizes (`limit` is already clamped).
6. **Search quality.** This uses SQL `LIKE` + an in-memory tag filter. For real corpora,
   swap `SearchNotesQueryHandler` for SQLite FTS5, or reuse the embeddings retriever from
   **RagStarter** — the tool signature does not change.

---

## Known limits

- **No pagination** in `list_recent_notes` beyond `limit` (fine for a starter).
- **No update/delete tools** — deliberately: destructive tools deserve a product decision.
- **No resource subscriptions** (the SDK supports them; not wired here).
- **Tags are stored as JSON**, so tag filtering happens in memory after the SQL query.
- **No OAuth** — see the production checklist.
