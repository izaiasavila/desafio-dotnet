using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FiscalDocuments.Infrastructure.Persistence;

internal sealed class SummarizedDocumentConfiguration : IEntityTypeConfiguration<SummarizedDocument>
{
    public void Configure(EntityTypeBuilder<SummarizedDocument> builder)
    {
        builder.ToTable("summarized_documents");

        builder.HasKey(d => d.DocumentId);
    }
}
