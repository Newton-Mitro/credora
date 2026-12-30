using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Application.Abstractions;
using Credora.Domain.Customers;
using Credora.Domain.Memberships;
using Credora.Domain.Shares;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class ShareAccountsControllerTests
{
    [Fact]
    public async Task OpeningCreatesAZeroShareAccountForAnActiveVerifiedMember()
    {
        var organizationId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId, userId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            context,
            context,
            new EphemeralDataProtectionProvider());
        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            CustomerType = CustomerType.Individual,
            FirstName = "Member",
            LastName = "Customer",
            Status = CustomerStatus.Verified
        };
        var member = new Member
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            CustomerId = customer.Id,
            Customer = customer,
            MemberNumber = "MB-001",
            Status = MemberStatus.Active
        };
        var product = new ShareProduct
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Code = "ORD",
            Name = "Ordinary shares",
            ShareClass = "Ordinary",
            UnitValue = 10m,
            CurrencyCode = "BDT",
            IsActive = true
        };
        db.AddRange(
            customer,
            member,
            product,
            ShareProductPolicyVersion.FromProduct(product, DateTimeOffset.UtcNow.AddMinutes(-1)));
        await db.SaveChangesAsync();

        var controller = new ShareAccountsController(db, context, context);
        var result = await controller.OpenAccount(
            new CreateShareAccountRequest(member.Id, product.Id),
            CancellationToken.None);

        var response = Assert.IsType<ShareAccountResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(member.Id, response.MemberId);
        Assert.Equal(0m, response.CurrentUnits);
        Assert.Equal(0m, response.CurrentValue);
        Assert.Single(await db.ShareAccounts.ToListAsync());
    }

    [Fact]
    public async Task PurchaseRequiresAnAlreadyOpenedShareAccount()
    {
        var organizationId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId, userId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            context,
            context,
            new EphemeralDataProtectionProvider());
        var controller = new ShareAccountsController(db, context, context);

        var result = await controller.CreatePurchase(
            new CreateSharePurchaseRequest(
                Guid.NewGuid(),
                Guid.NewGuid(),
                "1",
                Guid.NewGuid(),
                null),
            CancellationToken.None);

        var notFound = Assert.IsType<NotFoundObjectResult>(result.Result);
        Assert.Equal("The share account was not found in this organization.", notFound.Value);
        Assert.Empty(await db.ShareAccounts.ToListAsync());
        Assert.Empty(await db.SharePurchaseTransactions.ToListAsync());
    }

    private sealed class TestOrganizationContext(Guid organizationId, Guid userId) :
        IOrganizationContext,
        ICurrentActorContext
    {
        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => true;
        public Guid? UserId => userId;
    }
}
