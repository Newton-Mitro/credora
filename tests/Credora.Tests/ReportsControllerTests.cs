using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Application.Abstractions;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class ReportsControllerTests
{
    [Fact]
    public async Task DashboardCountsOnlyBranchesFromTheActiveOrganization()
    {
        var organizationId = Guid.NewGuid();
        var otherOrganizationId = Guid.NewGuid();
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        await using (var db = CreateDbContext(options, new TestOrganizationContext(organizationId)))
        {
            db.Organizations.AddRange(
                new Organization
                {
                    Id = organizationId,
                    Code = $"ORG-{organizationId:N}",
                    Name = "Active organization"
                },
                new Organization
                {
                    Id = otherOrganizationId,
                    Code = $"ORG-{otherOrganizationId:N}",
                    Name = "Other organization"
                });
            db.Branches.Add(new Branch
            {
                OrganizationId = organizationId,
                Code = "ACTIVE",
                Name = "Active branch"
            });
            await db.SaveChangesAsync();
        }

        await using (var otherDb = CreateDbContext(options, new TestOrganizationContext(otherOrganizationId)))
        {
            otherDb.Branches.Add(new Branch
            {
                OrganizationId = otherOrganizationId,
                Code = "OTHER",
                Name = "Other branch"
            });
            await otherDb.SaveChangesAsync();
        }

        await using var queryDb = CreateDbContext(options, new TestOrganizationContext(organizationId));
        var result = await new ReportsController(
                queryDb,
                new TestOrganizationContext(organizationId))
            .Dashboard(CancellationToken.None);

        var report = Assert.IsType<DashboardReportResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(1, report.BranchCount);
        Assert.True(report.LedgerBalanced);
        Assert.Equal("0.0", report.PostedLedgerDebits);
        Assert.Equal("0.0", report.PostedLedgerCredits);
    }

    [Fact]
    public async Task DashboardRejectsRequestsWithoutAnActiveOrganization()
    {
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var organizationContext = new TestOrganizationContext(null);
        await using var db = CreateDbContext(options, organizationContext);

        var result = await new ReportsController(db, organizationContext)
            .Dashboard(CancellationToken.None);

        Assert.Equal(
            "X-Organization-Id is required.",
            Assert.IsType<BadRequestObjectResult>(result.Result).Value);
    }

    private static CredoraDbContext CreateDbContext(
        DbContextOptions<CredoraDbContext> options,
        TestOrganizationContext context) =>
        new(options, context, context, new EphemeralDataProtectionProvider());

    private sealed class TestOrganizationContext(Guid? organizationId)
        : IOrganizationContext, ICurrentActorContext
    {
        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => organizationId.HasValue;
        public Guid? UserId => null;
    }
}
