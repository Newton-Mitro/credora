using Credora.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanApplicationRepaymentReceiptConfirmationConfiguration
    : IEntityTypeConfiguration<LoanApplicationRepaymentReceiptConfirmation>
{
    public void Configure(EntityTypeBuilder<LoanApplicationRepaymentReceiptConfirmation> builder)
    {
        builder.ToTable("loan_application_repayment_receipt_confirmations");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.EvidenceNotes).HasMaxLength(1000).IsRequired();
        builder.HasIndex(x => new { x.OrganizationId, x.ConfirmedByUserId, x.ConfirmedAt });
        builder.HasOne<LoanApplicationRepaymentEntry>()
            .WithOne(x => x.ReceiptConfirmation)
            .HasForeignKey<LoanApplicationRepaymentReceiptConfirmation>(
                x => new { x.RepaymentEntryId, x.OrganizationId })
            .HasPrincipalKey<LoanApplicationRepaymentEntry>(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
