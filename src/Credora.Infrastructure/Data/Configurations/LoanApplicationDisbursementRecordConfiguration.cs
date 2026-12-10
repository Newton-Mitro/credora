using Credora.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanApplicationDisbursementRecordConfiguration : IEntityTypeConfiguration<LoanApplicationDisbursementRecord>
{
    public void Configure(EntityTypeBuilder<LoanApplicationDisbursementRecord> builder)
    {
        builder.ToTable("loan_application_disbursement_records");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Amount).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(1000).IsRequired();
        builder.HasOne<LoanApplication>().WithOne(x => x.DisbursementRecord)
            .HasForeignKey<LoanApplicationDisbursementRecord>(x => new { x.LoanApplicationId, x.OrganizationId })
            .HasPrincipalKey<LoanApplication>(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
