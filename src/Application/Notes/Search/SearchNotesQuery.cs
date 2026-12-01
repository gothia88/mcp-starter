using McpStarter.Application.Abstractions.Messaging;
using McpStarter.SharedKernel;

namespace McpStarter.Application.Notes.Search;

/// <summary>
/// Free-text search across note titles and content, with an optional tag filter.
///
/// Implementation notes: this is a coarse SQL LIKE filter followed by an in-memory
/// tag filter (tags are stored as JSON). Perfectly fine for a starter; for real
/// corpora swap it for SQLite FTS5 or the semantic retriever from RagStarter.
/// </summary>
public sealed record SearchNotesQuery(
    string? Query = null,
    string? Tag = null,
    int Limit = 20) : IQuery<IReadOnlyList<NoteSummary>>;
