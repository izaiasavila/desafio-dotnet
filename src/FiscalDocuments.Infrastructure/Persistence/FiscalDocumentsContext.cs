using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Domain.SeedWork;

using Microsoft.EntityFrameworkCore;

using Npgsql;

namespace FiscalDocuments.Infrastructure.Persistence;

public sealed class FiscalDocumentsContext(DbContextOptions<FiscalDocumentsContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentContent> DocumentContents => Set<DocumentContent>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new DocumentConfiguration());
        modelBuilder.ApplyConfiguration(new DocumentContentConfiguration());
    }

    public override async Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            return await base.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            throw new DuplicateKeyException(ex);
        }
    }
}
