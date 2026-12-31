using Credora.Api.Controllers;
using Credora.Api.Contracts;
using Credora.Application.Abstractions;
using Credora.Domain.Customers;
using Credora.Domain.Deposits;
using Credora.Domain.Memberships;
using Credora.Domain.Organizations;
using Credora.Domain.Shares;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;

namespace Credora.Tests;

public sealed class MembersControllerTests
{
    [Fact]
    public async Task GetPaged_IncludesCustomerName()
    {
        var organizationId = Guid.NewGuid();
        var organizationContext = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            organizationContext,
            organizationContext,
            new EphemeralDataProtectionProvider());
        var customer = new Customer
        {
            OrganizationId = organizationId,
            CustomerType = CustomerType.Individual,
            FirstName = "Alex",
            LastName = "Morgan"
        };
        db.Members.Add(new Member
        {
            OrganizationId = organizationId,
            CustomerId = customer.Id,
            MemberNumber = "MB-003",
            Customer = customer
        });
        await db.SaveChangesAsync();

        var controller = new MembersController(db, organizationContext, null!);
        var result = await controller.GetPaged(new PaginationQuery(), CancellationToken.None);
        var pagedResponse = Assert.IsType<PagedResponse<MemberResponse>>(
            Assert.IsType<OkObjectResult>(result.Result).Value);

        Assert.Equal("Alex Morgan", Assert.Single(pagedResponse.Items).CustomerName);
    }

    [Fact]
    public async Task GetPortalAccounts_IncludesLinkedUserDisplayName()
    {
        var organizationId = Guid.NewGuid();
        var organizationContext = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            organizationContext,
            organizationContext,
            new EphemeralDataProtectionProvider());
        var userId = Guid.NewGuid();
        var memberId = Guid.NewGuid();
        db.Users.Add(new CredoraUser { Id = userId, DisplayName = "Portal Member" });
        db.MemberPortalAccounts.Add(new MemberPortalAccount
        {
            OrganizationId = organizationId,
            MemberId = memberId,
            CustomerId = Guid.NewGuid(),
            UserId = userId
        });
        await db.SaveChangesAsync();

        var controller = new MembersController(db, organizationContext, null!);
        var result = await controller.GetPortalAccounts(CancellationToken.None);
        var accounts = Assert.IsType<List<Credora.Api.Contracts.MemberPortalAccountSummary>>(
            Assert.IsType<OkObjectResult>(result.Result).Value);

        Assert.Equal("Portal Member", Assert.Single(accounts).UserDisplayName);
    }

    [Fact]
    public async Task GetCertificate_AllowsActiveMemberInPendingVerificationOrganization()
    {
        var organizationId = Guid.NewGuid();
        var organizationContext = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            organizationContext,
            organizationContext,
            new EphemeralDataProtectionProvider());
        var organization = new Organization
        {
            Id = organizationId,
            Code = "PENDING",
            Name = "Pending Organization"
        };
        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            CustomerType = CustomerType.Individual,
            FirstName = "Member",
            LastName = "Name"
        };
        var member = new Member
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            CustomerId = customer.Id,
            MemberNumber = "MB-001",
            Status = MemberStatus.Active
        };
        db.AddRange(organization, customer, member);
        await db.SaveChangesAsync();

        var controller = new MembersController(db, organizationContext, null!);
        var result = await controller.GetCertificate(member.Id, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<Credora.Api.Contracts.MemberCertificateResponse>(okResult.Value);
        Assert.Equal("Pending Organization", response.OrganizationName);
        Assert.Equal("Member Name", response.MemberName);
        Assert.Equal("MB-001", response.MemberNumber);
    }

    [Fact]
    public async Task GetCertificate_IncludesDepositAndShareBalancesFromPostedTransactionsOnly()
    {
        var organizationId = Guid.NewGuid();
        var organizationContext = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            organizationContext,
            organizationContext,
            new EphemeralDataProtectionProvider());
        var organization = new Organization
        {
            Id = organizationId,
            Code = "ORG",
            Name = "Organization"
        };
        var customer = new Customer
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            CustomerType = CustomerType.Individual,
            FirstName = "Member",
            LastName = "Name"
        };
        var member = new Member
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            CustomerId = customer.Id,
            MemberNumber = "MB-002",
            Status = MemberStatus.Active
        };
        var depositProduct = new DepositProduct
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Name = "Savings",
            CurrencyCode = "BDT"
        };
        var depositPolicy = DepositProductPolicyVersion.FromProduct(depositProduct, DateTimeOffset.UtcNow);
        var depositAccount = new DepositAccount
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            CustomerId = customer.Id,
            DepositProductId = depositProduct.Id,
            DepositProductPolicyVersionId = depositPolicy.Id,
            AccountReference = "D-001",
            CurrencyCode = "BDT",
            OpeningBalance = 100,
            CreatedById = Guid.NewGuid()
        };
        depositAccount.RecordOpeningDecision(
            DepositAccountDecision.Approved,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Approved");
        var shareProduct = new ShareProduct
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            Name = "Ordinary shares"
        };
        var shareAccount = new ShareAccount
        {
            Id = Guid.NewGuid(),
            OrganizationId = organizationId,
            MemberId = member.Id,
            ShareProductId = shareProduct.Id,
            AccountReference = "S-001",
            CurrencyCode = "BDT"
        };
        db.AddRange(
            organization,
            customer,
            member,
            depositProduct,
            depositPolicy,
            depositAccount,
            shareProduct,
            shareAccount,
            new DepositCashTransaction
            {
                OrganizationId = organizationId,
                DepositAccountId = depositAccount.Id,
                Amount = 25,
                Type = DepositCashTransactionType.Deposit,
                Status = DepositCashTransactionStatus.Posted
            },
            new DepositCashTransaction
            {
                OrganizationId = organizationId,
                DepositAccountId = depositAccount.Id,
                Amount = 5,
                Type = DepositCashTransactionType.Withdrawal,
                Status = DepositCashTransactionStatus.Posted
            },
            new DepositCashTransaction
            {
                OrganizationId = organizationId,
                DepositAccountId = depositAccount.Id,
                Amount = 900,
                Type = DepositCashTransactionType.Deposit,
                Status = DepositCashTransactionStatus.PendingApproval
            },
            new SharePurchaseTransaction
            {
                OrganizationId = organizationId,
                ShareAccountId = shareAccount.Id,
                Amount = 30,
                Status = SharePurchaseStatus.Posted
            },
            new SharePurchaseTransaction
            {
                OrganizationId = organizationId,
                ShareAccountId = shareAccount.Id,
                Amount = 800,
                Status = SharePurchaseStatus.PendingApproval
            });
        await db.SaveChangesAsync();

        var controller = new MembersController(db, organizationContext, null!);
        var result = await controller.GetCertificate(member.Id, CancellationToken.None);

        var okResult = Assert.IsType<OkObjectResult>(result.Result);
        var response = Assert.IsType<Credora.Api.Contracts.MemberCertificateResponse>(okResult.Value);
        var depositBalance = Assert.Single(response.Accounts, x => x.AccountType == "Deposit");
        var shareBalance = Assert.Single(response.Accounts, x => x.AccountType == "Share");
        Assert.Equal(120, depositBalance.CurrentBalance);
        Assert.Equal("D-001", depositBalance.AccountReference);
        Assert.Equal(30, shareBalance.CurrentBalance);
        Assert.Equal("S-001", shareBalance.AccountReference);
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
