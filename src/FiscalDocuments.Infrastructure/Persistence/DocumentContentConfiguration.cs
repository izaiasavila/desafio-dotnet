using FiscalDocuments.Domain.Documents;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FiscalDocuments.Infrastructure.Persistence;

internal sealed class DocumentContentConfiguration : IEntityTypeConfiguration<DocumentContent>
{
    public void Configure(EntityTypeBuilder<DocumentContent> builder)
    {
        builder.ToTable("document_contents");

        builder.HasKey(c => c.DocumentId);
        builder.HasOne<Document>().WithOne().HasForeignKey<DocumentContent>(c => c.DocumentId);
    }
}
