using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace FiscalDocuments.Infrastructure.Persistence;

internal sealed class DailySummaryConfiguration : IEntityTypeConfiguration<DailySummary>
{
    public void Configure(EntityTypeBuilder<DailySummary> builder)
    {
        builder.ToTable("daily_summaries");

        builder.HasKey(s => new { s.Date, s.Type, s.IssuerUf });
        builder.Property(s => s.Type).HasConversion<string>().HasMaxLength(10);
        builder.Property(s => s.IssuerUf).HasMaxLength(2);
        builder.Property(s => s.TotalAmount).HasPrecision(18, 2);
    }
}
