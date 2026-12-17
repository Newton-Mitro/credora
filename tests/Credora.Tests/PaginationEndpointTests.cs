using System.ComponentModel.DataAnnotations;
using System.Reflection;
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

    [Fact]
    public async Task BranchCanBeUpdatedWithinItsOrganization()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            context,
            context,
            new EphemeralDataProtectionProvider());
        var branch = new Branch
        {
            OrganizationId = organizationId,
            Code = "NORTH",
            Name = "North Branch",
            Address = "Old address",
            Phone = "555-0100"
        };
        db.Branches.Add(branch);
        await db.SaveChangesAsync();

        var action = await new BranchesController(db, context).Update(
            branch.Id,
            new UpdateBranchRequest("north-2", "North Office", "New address", "555-0120", false),
            CancellationToken.None);

        var updated = Assert.IsType<Branch>(Assert.IsType<OkObjectResult>(action.Result).Value);
        Assert.Equal("NORTH-2", updated.Code);
        Assert.Equal("North Office", updated.Name);
        Assert.Equal("New address", updated.Address);
        Assert.Equal("555-0120", updated.Phone);
        Assert.False(updated.IsActive);
    }

    [Fact]
    public async Task BranchUpdateRejectsDuplicateCode()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            context,
            context,
            new EphemeralDataProtectionProvider());
        var branch = new Branch { OrganizationId = organizationId, Code = "NORTH", Name = "North Branch" };
        db.Branches.AddRange(
            branch,
            new Branch { OrganizationId = organizationId, Code = "SOUTH", Name = "South Branch" });
        await db.SaveChangesAsync();

        var action = await new BranchesController(db, context).Update(
            branch.Id,
            new UpdateBranchRequest("south", "North Branch", null, null, true),
            CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(action.Result);
    }

    [Fact]
    public async Task BranchGetAndUpdateDoNotExposeAnotherOrganization()
    {
        var organizationId = Guid.NewGuid();
        var otherOrganizationId = Guid.NewGuid();
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var otherContext = new TestOrganizationContext(otherOrganizationId);
        var branch = new Branch
        {
            OrganizationId = otherOrganizationId,
            Code = "OTHER",
            Name = "Other branch"
        };
        await using (var otherDb = new CredoraDbContext(
                         options,
                         otherContext,
                         otherContext,
                         new EphemeralDataProtectionProvider()))
        {
            otherDb.Branches.Add(branch);
            await otherDb.SaveChangesAsync();
        }

        var context = new TestOrganizationContext(organizationId);
        await using var db = new CredoraDbContext(
            options,
            context,
            context,
            new EphemeralDataProtectionProvider());
        var controller = new BranchesController(db, context);

        var getAction = await controller.Get(branch.Id, CancellationToken.None);
        var updateAction = await controller.Update(
            branch.Id,
            new UpdateBranchRequest("CHANGED", "Changed branch", null, null, false),
            CancellationToken.None);

        Assert.IsType<NotFoundResult>(getAction.Result);
        Assert.IsType<NotFoundResult>(updateAction.Result);
    }

    [Theory]
    [InlineData(typeof(CreateBranchRequest))]
    [InlineData(typeof(UpdateBranchRequest))]
    public void BranchRequestValidationMetadataIsAttachedToConstructorParameters(Type requestType)
    {
        var constructor = Assert.Single(requestType.GetConstructors());
        var parameters = constructor.GetParameters();

        foreach (var parameter in parameters)
        {
            var property = requestType.GetProperty(parameter.Name!);
            Assert.NotNull(property);
            Assert.Empty(property!.GetCustomAttributes<ValidationAttribute>());
        }

        foreach (var parameterName in new[] { "Code", "Name" })
        {
            var parameter = parameters.Single(item => item.Name == parameterName);
            Assert.Contains(
                parameter.GetCustomAttributes<ValidationAttribute>(),
                attribute => attribute is RequiredAttribute);
        }

        var phoneParameter = parameters.Single(item => item.Name == "Phone");
        Assert.Contains(
            phoneParameter.GetCustomAttributes<ValidationAttribute>(),
            attribute => attribute is StringLengthAttribute);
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
