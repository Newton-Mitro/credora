using Credora.Domain.Deposits;
using Credora.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class DepositAccountOpeningDecisionRecordConfiguration
    : IEntityTypeConfiguration<DepositAccountOpeningDecisionRecord>
{
    public void Configure(EntityTypeBuilder<DepositAccountOpeningDecisionRecord> builder)
    {
        builder.ToTable("deposit_account_opening_decisions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Decision).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(1000).IsRequired();
        builder.HasOne(x => x.DepositAccount).WithOne(x => x.OpeningDecision)
            .HasForeignKey<DepositAccountOpeningDecisionRecord>(x => new { x.DepositAccountId, x.OrganizationId })
            .HasPrincipalKey<DepositAccount>(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasIndex(x => new { x.DepositAccountId, x.OrganizationId })
            .IsUnique()
            .HasDatabaseName("UX_deposit_account_opening_decision");
        builder.HasOne<CredoraUser>().WithMany()
            .HasForeignKey(x => x.ApproverUserId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
