using FiscalDocuments.Domain.Documents;

using MediatR;

namespace FiscalDocuments.Application.Commands;

public sealed class DeleteDocumentCommandHandler(IDocumentRepository documents, TimeProvider clock) : IRequestHandler<DeleteDocumentCommand, bool>
{
    public async Task<bool> Handle(DeleteDocumentCommand command, CancellationToken cancellationToken)
    {
        var document = await documents.GetByIdAsync(command.Id, cancellationToken);

        if (document is null)
        {
            return false;
        }

        document.Delete(clock.GetUtcNow());
        await documents.UnitOfWork.SaveChangesAsync(cancellationToken);
        return true;
    }
}
