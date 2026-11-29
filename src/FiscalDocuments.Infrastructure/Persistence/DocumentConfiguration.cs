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
        builder.Property(d => d.RecipientCpfCnpj).HasMaxLength(14);
        builder.Property(d => d.TotalAmount).HasPrecision(15, 2);
        builder.Property(d => d.XmlHash).HasMaxLength(64);
        builder.Property(d => d.Status).HasConversion<string>().HasMaxLength(10);
        // Vira a coluna de sistema xmin, que o PostgreSQL muda a cada alteração da linha (ADR 12)
        builder.Property(d => d.Version).IsRowVersion();

        builder.HasIndex(d => new { d.Type, d.AccessKey }).IsUnique();

        // As consultas não enxergam o documento excluído; quem precisa dele usa IgnoreQueryFilters (ADR 12)
        builder.HasQueryFilter(d => d.DeletedAt == null);

        // Na mesma ordem da listagem, para o banco ler só a página pedida. Tipo e UF ficam sem índice:
        // têm poucos valores, e o PostgreSQL não usa o índice quando muitas linhas batem com o filtro
        builder.HasIndex(d => new { d.IssuedAt, d.Id });
        // As notas de um cliente por período: primeiro o CPF ou CNPJ, depois a data
        builder.HasIndex(d => new { d.IssuerCpfCnpj, d.IssuedAt });
        builder.HasIndex(d => new { d.RecipientCpfCnpj, d.IssuedAt });
    }
}
