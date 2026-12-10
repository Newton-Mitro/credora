using Credora.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanApplicationRestructuringAssessmentConfiguration
    : IEntityTypeConfiguration<LoanApplicationRestructuringAssessment>
{
    public void Configure(EntityTypeBuilder<LoanApplicationRestructuringAssessment> builder)
    {
        builder.ToTable("loan_application_restructuring_assessments");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AssessmentNotes).HasMaxLength(1000).IsRequired();
        builder.HasIndex(x => new { x.OrganizationId, x.AssessedByUserId, x.AssessedAt });
        builder.HasOne<LoanApplicationRestructuringRequest>()
            .WithOne(x => x.Assessment)
            .HasForeignKey<LoanApplicationRestructuringAssessment>(
                x => new { x.RestructuringRequestId, x.OrganizationId })
            .HasPrincipalKey<LoanApplicationRestructuringRequest>(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
