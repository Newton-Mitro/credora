using Credora.Api.Controllers;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Customers;
using Credora.Domain.Memberships;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class MemberPortalFoundationTests
{
    [Fact]
    public async Task ProfileReturnsOnlyLinkedActiveMember()
    {
        var organizationId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customer = new Customer
        {
            OrganizationId = organizationId,
            CustomerType = CustomerType.Individual,
            FirstName = "Member",
            LastName = "One",
            Status = CustomerStatus.Verified
        };
        var member = new Member
        {
            OrganizationId = organizationId,
            CustomerId = customer.Id,
            MemberNumber = "MBR-001",
            Status = MemberStatus.Active,
            ActivatedAt = DateTimeOffset.UtcNow
        };
        var portal = new MemberPortalAccount
        {
            OrganizationId = organizationId,
            UserId = userId,
            CustomerId = customer.Id,
            MemberId = member.Id,
            IsActive = true
        };

        var context = new TestOrganizationContext(organizationId, userId);
        await using var db = CreateDbContext(CreateOptions(), context);
        db.Organizations.Add(new Organization
        {
            Id = organizationId,
            Code = "ORG-1",
            Name = "Test Cooperative",
            CurrencyCode = "BDT"
        });
        db.Customers.Add(customer);
        db.Members.Add(member);
        db.MemberPortalAccounts.Add(portal);
        await db.SaveChangesAsync();

        var controller = CreateController(db, context);
        var result = await controller.Profile(CancellationToken.None);
        var response = Assert.IsType<MemberProfileResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);

        Assert.Equal(member.Id, response.MemberId);
        Assert.Equal(customer.Id, response.CustomerId);
        Assert.Equal("MBR-001", response.MemberNumber);
        Assert.Equal("Member One", response.DisplayName);
    }

    [Fact]
    public async Task ProfileRejectsMemberPortalAccountFromDifferentOrganization()
    {
        var activeOrganizationId = Guid.NewGuid();
        var linkedOrganizationId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var customer = new Customer
        {
            OrganizationId = linkedOrganizationId,
            CustomerType = CustomerType.Individual,
            FirstName = "Other",
            LastName = "Member",
            Status = CustomerStatus.Verified
        };
        var member = new Member
        {
            OrganizationId = linkedOrganizationId,
            CustomerId = customer.Id,
            MemberNumber = "MBR-002",
            Status = MemberStatus.Active
        };
        var portal = new MemberPortalAccount
        {
            OrganizationId = linkedOrganizationId,
            UserId = userId,
            CustomerId = customer.Id,
            MemberId = member.Id,
            IsActive = true
        };

        var options = CreateOptions();
        var linkedContext = new TestOrganizationContext(linkedOrganizationId, userId);
        await using (var linkedDb = CreateDbContext(options, linkedContext))
        {
            linkedDb.Customers.Add(customer);
            linkedDb.Members.Add(member);
            linkedDb.MemberPortalAccounts.Add(portal);
            await linkedDb.SaveChangesAsync();
        }

        var context = new TestOrganizationContext(activeOrganizationId, userId);
        await using var db = CreateDbContext(options, context);
        var result = await CreateController(db, context).Profile(CancellationToken.None);
        Assert.IsType<ForbidResult>(result.Result);
    }

    [Fact]
    public void MemberPortalAccountUsesCompositeOrganizationForeignKeys()
    {
        var context = new TestOrganizationContext(Guid.NewGuid(), Guid.NewGuid());
        using var db = CreateDbContext(CreateOptions(), context);
        var entity = db.Model.FindEntityType(typeof(MemberPortalAccount))!;

        var memberForeignKey = Assert.Single(
            entity.GetForeignKeys(),
            foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(Member));
        var customerForeignKey = Assert.Single(
            entity.GetForeignKeys(),
            foreignKey => foreignKey.PrincipalEntityType.ClrType == typeof(Customer));

        Assert.Equal(
            [nameof(MemberPortalAccount.MemberId), nameof(MemberPortalAccount.OrganizationId)],
            memberForeignKey.Properties.Select(property => property.Name));
        Assert.Equal(
            [nameof(MemberPortalAccount.CustomerId), nameof(MemberPortalAccount.OrganizationId)],
            customerForeignKey.Properties.Select(property => property.Name));
        Assert.True(entity.GetIndexes().Single(index =>
            index.Properties.Any(property => property.Name == nameof(MemberPortalAccount.UserId))).IsUnique);
        Assert.NotEmpty(entity.GetDeclaredQueryFilters());
    }

    private static DbContextOptions<CredoraDbContext> CreateOptions() =>
        new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

    private static CredoraDbContext CreateDbContext(
        DbContextOptions<CredoraDbContext> options,
        TestOrganizationContext context) =>
        new(options, context, context, new EphemeralDataProtectionProvider());

    private static MemberPortalController CreateController(
        CredoraDbContext db,
        TestOrganizationContext context)
    {
        var controller = new MemberPortalController(db, context);
        controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
        controller.HttpContext.Request.Headers["X-Organization-Id"] =
            context.OrganizationId?.ToString();
        return controller;
    }

    private sealed class TestOrganizationContext(
        Guid organizationId,
        Guid userId) : IOrganizationContext, ICurrentActorContext
    {
        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => true;
        public Guid? UserId => userId;
    }
}
