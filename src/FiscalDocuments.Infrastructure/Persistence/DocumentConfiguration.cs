using FiscalDocuments.Domain.Documents;

using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FiscalDocuments.Infrastructure.Persistence;

internal sealed class DocumentConfiguration : IEntityTypeConfiguration<Document>
{
    public void Configure(EntityTypeBuilder<Document> builder)
    {
        builder.ToTable("documents");

        builder.HasKey(d => d.Id);
        builder.Property(d => d.Type).HasConversion<string>().HasMaxLength(10);
        builder.Property(d => d.AccessKey).HasMaxLength(50);
        builder.Property(d => d.IssuerCpfCnpj).HasMaxLength(14);
        builder.Property(d => d.IssuerUf).HasMaxLength(2);
        builder.Property(d => d.TotalAmount).HasPrecision(15, 2);
        builder.Property(d => d.XmlHash).HasMaxLength(64);

        builder.HasIndex(d => new { d.Type, d.AccessKey }).IsUnique();
    }
}
