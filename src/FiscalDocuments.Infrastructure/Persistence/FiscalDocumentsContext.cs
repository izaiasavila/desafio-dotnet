using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Domain.SeedWork;
using FiscalDocuments.Infrastructure.Messaging;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace FiscalDocuments.Infrastructure.Persistence;

public sealed class FiscalDocumentsContext(DbContextOptions<FiscalDocumentsContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentContent> DocumentContents => Set<DocumentContent>();
    public DbSet<OutboxMessage> OutboxMessages => Set<OutboxMessage>();
    public DbSet<DailySummary> DailySummaries => Set<DailySummary>();
    public DbSet<SummarizedDocument> SummarizedDocuments => Set<SummarizedDocument>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new DocumentConfiguration());
        modelBuilder.ApplyConfiguration(new DocumentContentConfiguration());
        modelBuilder.ApplyConfiguration(new OutboxMessageConfiguration());
        modelBuilder.ApplyConfiguration(new DailySummaryConfiguration());
        modelBuilder.ApplyConfiguration(new SummarizedDocumentConfiguration());
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException ex)
        {
            throw new ConcurrencyException(ex);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new DuplicateKeyException(ex);
        }
    }
}
