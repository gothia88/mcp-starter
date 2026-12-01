using McpStarter.SharedKernel;

namespace McpStarter.Domain.Notes;

public static class NoteErrors
{
    public static Error NotFound(Guid noteId) =>
        Error.NotFound("Notes.NotFound", $"Note '{noteId}' was not found.");

    public static Error EmptyTitle() =>
        Error.Validation("Notes.EmptyTitle", "The title cannot be empty.");

    public static Error TitleTooLong() =>
        Error.Validation("Notes.TitleTooLong", $"The title must be at most {Note.MaxTitleLength} characters.");

    public static Error EmptyContent() =>
        Error.Validation("Notes.EmptyContent", "The content cannot be empty.");

    public static Error ContentTooLong() =>
        Error.Validation("Notes.ContentTooLong", $"The content must be at most {Note.MaxContentLength} characters.");

    public static Error TooManyTags() =>
        Error.Validation("Notes.TooManyTags", $"A note can have at most {Note.MaxTags} tags.");

    public static Error InvalidTag(string tag) =>
        Error.Validation("Notes.InvalidTag", $"Tag '{tag}' must be at most {Note.MaxTagLength} characters.");
}
