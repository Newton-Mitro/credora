using Credora.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using OrganizationEntity = Credora.Domain.Organizations.Organization;

namespace Credora.Infrastructure.Data.Configurations;

public sealed class TellerCashTransferConfiguration : IEntityTypeConfiguration<TellerCashTransfer>
{
    public void Configure(EntityTypeBuilder<TellerCashTransfer> builder)
    {
        builder.ToTable("teller_cash_transfers", table =>
        {
            table.HasCheckConstraint(
                "CK_teller_cash_transfers_amount_and_sessions",
                "\"Amount\" > 0 AND \"FromTellerSessionId\" <> \"ToTellerSessionId\"");
            table.HasCheckConstraint(
                "CK_teller_cash_transfers_resolution",
                "(\"Status\" = 'Pending' AND \"ResolvedAt\" IS NULL AND \"ResolvedById\" IS NULL) OR " +
                "(\"Status\" IN ('Accepted', 'Cancelled') AND \"ResolvedAt\" IS NOT NULL AND \"ResolvedById\" IS NOT NULL)");
        });
        builder.HasKey(x => x.Id);
        builder.HasAlternateKey(x => new { x.Id, x.OrganizationId });
        builder.Property(x => x.Amount).HasPrecision(18, 4);
        builder.Property(x => x.Reason).HasMaxLength(500).IsRequired();
        builder.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        builder.HasIndex(x => new { x.OrganizationId, x.FromTellerSessionId, x.Status });
        builder.HasIndex(x => new { x.OrganizationId, x.ToTellerSessionId, x.Status });
        builder.HasOne<TellerSession>()
            .WithMany()
            .HasForeignKey(x => new { x.FromTellerSessionId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<TellerSession>()
            .WithMany()
            .HasForeignKey(x => new { x.ToTellerSessionId, x.OrganizationId })
            .HasPrincipalKey(x => new { x.Id, x.OrganizationId })
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne<OrganizationEntity>()
            .WithMany()
            .HasForeignKey(x => x.OrganizationId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
