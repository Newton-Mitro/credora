using Credora.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanEligibilityAssessmentConfiguration : IEntityTypeConfiguration<LoanEligibilityAssessment>
{
    public void Configure(EntityTypeBuilder<LoanEligibilityAssessment> builder)
    {
        builder.ToTable("loan_eligibility_assessments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Decision).HasConversion<string>().HasMaxLength(40).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(1000).IsRequired();
        builder.HasIndex(x => new { x.OrganizationId, x.LoanApplicationId, x.AssessedAt });
        builder.HasOne<LoanApplication>().WithMany(x => x.EligibilityAssessments)
            .HasForeignKey(x => new { x.LoanApplicationId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
