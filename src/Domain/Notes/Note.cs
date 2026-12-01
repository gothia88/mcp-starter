namespace McpStarter.Domain.Notes;

/// <summary>
/// A knowledge-base note. Deliberately small: the point of this starter is the MCP
/// surface, not the domain model.
/// </summary>
public sealed class Note
{
    public const int MaxTags = 10;
    public const int MaxTitleLength = 200;
    public const int MaxContentLength = 20_000;
    public const int MaxTagLength = 40;

    public Guid Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Content { get; set; } = string.Empty;

    /// <summary>Normalized (lower-case, distinct) tags.</summary>
    public List<string> Tags { get; set; } = [];

    public DateTime CreatedAtUtc { get; set; }

    public DateTime UpdatedAtUtc { get; set; }

    public static List<string> NormalizeTags(IEnumerable<string>? tags) =>
        tags is null
            ? []
            : [.. tags
                .Where(tag => !string.IsNullOrWhiteSpace(tag))
                .Select(tag => tag.Trim().ToLowerInvariant())
                .Where(tag => tag.Length > 0)
                .Distinct(StringComparer.Ordinal)
                .Take(MaxTags)];
}
