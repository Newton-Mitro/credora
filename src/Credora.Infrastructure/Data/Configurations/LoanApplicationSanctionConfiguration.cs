using Credora.Domain.Loans;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class LoanApplicationSanctionConfiguration : IEntityTypeConfiguration<LoanApplicationSanction>
{
    public void Configure(EntityTypeBuilder<LoanApplicationSanction> builder)
    {
        builder.ToTable("loan_application_sanctions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.SanctionedAmount).HasPrecision(18, 4).IsRequired();
        builder.Property(x => x.TermMonths);
        builder.Property(x => x.CurrencyCode).HasMaxLength(3).IsRequired();
        builder.Property(x => x.Notes).HasMaxLength(1000).IsRequired();
        builder.HasOne<LoanApplication>().WithOne(x => x.Sanction)
            .HasForeignKey<LoanApplicationSanction>(x => new { x.LoanApplicationId, x.OrganizationId })
            .HasPrincipalKey<LoanApplication>(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
    }
}
