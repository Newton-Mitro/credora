using Credora.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanApplicationApprovalConfiguration : IEntityTypeConfiguration<LoanApplicationApproval>
{
    public void Configure(EntityTypeBuilder<LoanApplicationApproval> builder)
    {
        builder.ToTable("loan_application_approvals");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Decision).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(1000).IsRequired();
        builder.HasIndex(x => new { x.OrganizationId, x.LoanApplicationId, x.DecidedAt });
        builder.HasOne<LoanApplication>().WithMany(x => x.Approvals)
            .HasForeignKey(x => new { x.LoanApplicationId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
