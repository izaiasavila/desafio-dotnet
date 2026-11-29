using FiscalDocuments.Application.Documents;
using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Domain.SeedWork;

using MediatR;

namespace FiscalDocuments.Application.Commands;

public sealed class UpdateDocumentStatusCommandHandler(IDocumentRepository documents) : IRequestHandler<UpdateDocumentStatusCommand, uint?>
{
    public async Task<uint?> Handle(UpdateDocumentStatusCommand command, CancellationToken cancellationToken)
    {
        var document = await documents.GetByIdAsync(command.Id, cancellationToken);

        if (document is null)
        {
            return null;
        }

        if (document.DeletedAt is not null)
        {
            throw new DocumentDeletedException();
        }

        // Alguém alterou o documento depois que o cliente leu. Se a mudança vier entre esta leitura
        // e a gravação, o banco recusa pelo xmin e o SaveChanges lança a mesma exceção
        if (document.Version != command.Version)
        {
            throw new ConcurrencyException();
        }

        document.ChangeStatus(command.Status);
        await documents.UnitOfWork.SaveChangesAsync(cancellationToken);
        return document.Version;
    }
}
