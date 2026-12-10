using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Application.Abstractions;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class PaginationEndpointTests
{
    [Fact]
    public async Task BranchPageReturnsStableSliceAndOrganizationScopedTotal()
    {
        var organizationId = Guid.NewGuid();
        var otherOrganizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            context,
            context,
            new EphemeralDataProtectionProvider());
        db.Branches.AddRange(
            new Branch { OrganizationId = organizationId, Code = "B", Name = "Beta" },
            new Branch { OrganizationId = organizationId, Code = "A", Name = "Alpha" },
            new Branch { OrganizationId = organizationId, Code = "C", Name = "Charlie" });
        await db.SaveChangesAsync();

        var otherContext = new TestOrganizationContext(otherOrganizationId);
        await using var otherDb = new CredoraDbContext(
            options,
            otherContext,
            otherContext,
            new EphemeralDataProtectionProvider());
        otherDb.Branches.Add(
            new Branch { OrganizationId = otherOrganizationId, Code = "X", Name = "Outside organization" });
        await otherDb.SaveChangesAsync();

        var controller = new BranchesController(db, context);
        var action = await controller.GetPaged(
            new PaginationQuery { Page = 2, PageSize = 1 },
            CancellationToken.None);

        var response = Assert.IsType<PagedResponse<Branch>>(
            Assert.IsType<OkObjectResult>(action.Result).Value);
        Assert.Equal(3, response.TotalCount);
        Assert.Equal(3, response.TotalPages);
        Assert.Equal("Beta", Assert.Single(response.Items).Name);
    }

    [Fact]
    public async Task BranchPageRejectsInvalidPageSize()
    {
        var context = new TestOrganizationContext(Guid.NewGuid());
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            context,
            context,
            new EphemeralDataProtectionProvider());

        var action = await new BranchesController(db, context).GetPaged(
            new PaginationQuery { PageSize = PaginationQuery.MaximumPageSize + 1 },
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(action.Result);
    }

    private sealed class TestOrganizationContext(Guid organizationId) :
        IOrganizationContext,
        ICurrentActorContext
    {
        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => true;
        public Guid? UserId => null;
    }
}
