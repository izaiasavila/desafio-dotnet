using FiscalDocuments.Domain.Documents;
using FiscalDocuments.Domain.SeedWork;

using Microsoft.EntityFrameworkCore;

namespace FiscalDocuments.Infrastructure.Persistence;

public sealed class FiscalDocumentsContext(DbContextOptions<FiscalDocumentsContext> options) : DbContext(options), IUnitOfWork
{
    public DbSet<Document> Documents => Set<Document>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfiguration(new DocumentConfiguration());
    }
}
