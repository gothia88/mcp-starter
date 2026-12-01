using McpStarter.Application.Abstractions.Data;
using McpStarter.Application.Abstractions.Messaging;
using McpStarter.Domain.Notes;
using McpStarter.SharedKernel;
using Microsoft.EntityFrameworkCore;

namespace McpStarter.Application.Notes.Get;

public sealed record GetNoteQuery(Guid Id) : IQuery<NoteDetail>;

internal sealed class GetNoteQueryHandler(INotesDbContext context)
    : IQueryHandler<GetNoteQuery, NoteDetail>
{
    public async Task<Result<NoteDetail>> Handle(
        GetNoteQuery query,
        CancellationToken cancellationToken)
    {
        Note? note = await context.Notes
            .AsNoTracking()
            .SingleOrDefaultAsync(n => n.Id == query.Id, cancellationToken);

        return note is null
            ? Result.Failure<NoteDetail>(NoteErrors.NotFound(query.Id))
            : NoteDetail.From(note);
    }
}
