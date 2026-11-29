using FiscalDocuments.Application.Summaries;
using FiscalDocuments.Domain.Documents;

using Microsoft.EntityFrameworkCore;

namespace FiscalDocuments.Infrastructure.Persistence;

public sealed class DailySummaryRepository(FiscalDocumentsContext context) : IDailySummaryRepository
{
    public async Task<bool> AddAsync(Guid documentId, DateOnly date, DocumentType type, string issuerUf, decimal totalAmount, CancellationToken cancellationToken)
    {
        await using var transaction = await context.Database.BeginTransactionAsync(cancellationToken);

        // Duas cópias do mesmo evento ao mesmo tempo: a segunda espera a primeira terminar e cai no conflito
        var registered = await context.Database.ExecuteSqlAsync($"""
            INSERT INTO summarized_documents ("DocumentId") VALUES ({documentId})
            ON CONFLICT DO NOTHING
            """, cancellationToken);

        if (registered == 0)
        {
            return false;
        }

        // Um comando só: dois documentos do mesmo dia processados juntos não perdem soma
        await context.Database.ExecuteSqlAsync($"""
            INSERT INTO daily_summaries ("Date", "Type", "IssuerUf", "Count", "TotalAmount")
            VALUES ({date}, {type.ToString()}, {issuerUf}, 1, {totalAmount})
            ON CONFLICT ("Date", "Type", "IssuerUf") DO UPDATE
            SET "Count" = daily_summaries."Count" + 1,
                "TotalAmount" = daily_summaries."TotalAmount" + EXCLUDED."TotalAmount"
            """, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return true;
    }
}
