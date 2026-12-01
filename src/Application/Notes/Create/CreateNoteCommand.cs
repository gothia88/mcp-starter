using FluentValidation;
using McpStarter.Application.Abstractions.Data;
using McpStarter.Application.Abstractions.Messaging;
using McpStarter.Domain.Notes;
using McpStarter.SharedKernel;

namespace McpStarter.Application.Notes.Create;

public sealed record CreateNoteCommand(
    string Title,
    string Content,
    IReadOnlyList<string>? Tags = null) : ICommand<NoteDetail>;

public sealed class CreateNoteCommandValidator : AbstractValidator<CreateNoteCommand>
{
    public CreateNoteCommandValidator()
    {
        RuleFor(c => c.Title)
            .NotEmpty().WithMessage("The title cannot be empty.")
            .MaximumLength(Note.MaxTitleLength);

        RuleFor(c => c.Content)
            .NotEmpty().WithMessage("The content cannot be empty.")
            .MaximumLength(Note.MaxContentLength);

        RuleFor(c => c.Tags)
            .Must(tags => tags is null || tags.Count <= Note.MaxTags)
            .WithMessage($"A note can have at most {Note.MaxTags} tags.");

        RuleForEach(c => c.Tags)
            .MaximumLength(Note.MaxTagLength)
            .When(c => c.Tags is not null);
    }
}

internal sealed class CreateNoteCommandHandler(
    INotesDbContext context,
    IDateTimeProvider dateTimeProvider)
    : ICommandHandler<CreateNoteCommand, NoteDetail>
{
    public async Task<Result<NoteDetail>> Handle(
        CreateNoteCommand command,
        CancellationToken cancellationToken)
    {
        string title = command.Title.Trim();
        string content = command.Content.Trim();

        if (title.Length == 0)
        {
            return Result.Failure<NoteDetail>(NoteErrors.EmptyTitle());
        }

        if (content.Length == 0)
        {
            return Result.Failure<NoteDetail>(NoteErrors.EmptyContent());
        }

        List<string> tags = Note.NormalizeTags(command.Tags);

        if (tags.Any(tag => tag.Length > Note.MaxTagLength))
        {
            string invalid = tags.First(tag => tag.Length > Note.MaxTagLength);
            return Result.Failure<NoteDetail>(NoteErrors.InvalidTag(invalid));
        }

        DateTime now = dateTimeProvider.UtcNow;

        var note = new Note
        {
            Id = Guid.NewGuid(),
            Title = title,
            Content = content,
            Tags = tags,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };

        context.Notes.Add(note);
        await context.SaveChangesAsync(cancellationToken);

        return NoteDetail.From(note);
    }
}
