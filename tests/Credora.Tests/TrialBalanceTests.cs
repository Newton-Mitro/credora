using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Application.Abstractions;
using Credora.Domain.Accounting;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class TrialBalanceTests
{
    [Fact]
    public async Task GetAggregatesPostedEntriesByAccountAndBalancedRange()
    {
        var organizationId = Guid.NewGuid();
        var organizationContext = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var cash = CreateAccount(organizationId, "100", "Cash", ChartAccountType.Asset, NormalBalance.Debit);
        var capital = CreateAccount(organizationId, "300", "Capital", ChartAccountType.Equity, NormalBalance.Credit);

        await using (var db = CreateDbContext(options, organizationContext))
        {
            db.Organizations.Add(new Organization
            {
                Id = organizationId,
                Code = $"ORG-{organizationId:N}",
                Name = "Trial balance organization",
                CurrencyCode = "BDT"
            });
            db.ChartOfAccounts.AddRange(cash, capital);
            AddPostedVoucher(db, organizationId, cash, capital, new DateOnly(2026, 3, 1), 12.5m);
            AddPostedVoucher(db, organizationId, cash, capital, new DateOnly(2026, 4, 1), 4m);
            await db.SaveChangesAsync();
        }

        await using var queryDb = CreateDbContext(options, organizationContext);
        var result = await new TrialBalanceController(queryDb, organizationContext).Get(
            new DateOnly(2026, 3, 1),
            new DateOnly(2026, 3, 31),
            null,
            CancellationToken.None);
        var response = Assert.IsType<TrialBalanceResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);

        Assert.Equal(2, response.Rows.Count);
        Assert.Equal("12.5", response.TotalDebits);
        Assert.Equal("12.5", response.TotalCredits);
        Assert.True(response.IsBalanced);
        Assert.Contains(response.Rows, row => row.AccountCode == "100" && row.DebitBalance == "12.5");
        Assert.Contains(response.Rows, row => row.AccountCode == "300" && row.CreditBalance == "12.5");
    }

    [Fact]
    public async Task GetRejectsInvalidRangeAndSearchesByAccount()
    {
        var organizationId = Guid.NewGuid();
        var organizationContext = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = CreateDbContext(options, organizationContext);
        var invalid = await new TrialBalanceController(db, organizationContext).Get(
            new DateOnly(2026, 4, 1),
            new DateOnly(2026, 3, 1),
            null,
            CancellationToken.None);
        Assert.Equal(
            "The start date must be on or before the end date.",
            Assert.IsType<BadRequestObjectResult>(invalid.Result).Value);

        var cash = CreateAccount(organizationId, "100", "Cash", ChartAccountType.Asset, NormalBalance.Debit);
        var capital = CreateAccount(organizationId, "300", "Capital", ChartAccountType.Equity, NormalBalance.Credit);
        db.Organizations.Add(new Organization
        {
            Id = organizationId,
            Code = $"ORG-{organizationId:N}",
            Name = "Trial balance organization",
            CurrencyCode = "BDT"
        });
        db.ChartOfAccounts.AddRange(cash, capital);
        AddPostedVoucher(db, organizationId, cash, capital, new DateOnly(2026, 3, 1), 10m);
        await db.SaveChangesAsync();

        var result = await new TrialBalanceController(db, organizationContext).Get(
            null,
            null,
            "100",
            CancellationToken.None);
        var response = Assert.IsType<TrialBalanceResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Single(response.Rows);
        Assert.Equal("100", response.Rows[0].AccountCode);
    }

    private static void AddPostedVoucher(
        CredoraDbContext db,
        Guid organizationId,
        ChartOfAccount debitAccount,
        ChartOfAccount creditAccount,
        DateOnly postingDate,
        decimal amount)
    {
        var voucher = new JournalVoucher
        {
            OrganizationId = organizationId,
            TransactionDate = postingDate,
            Description = $"Posting {postingDate}",
            CurrencyCode = "BDT",
            Status = JournalVoucherStatus.Posted
        };
        var debitLine = new JournalVoucherLine
        {
            OrganizationId = organizationId,
            JournalVoucherId = voucher.Id,
            ChartOfAccountId = debitAccount.Id,
            Side = JournalEntrySide.Debit,
            Amount = amount
        };
        var creditLine = new JournalVoucherLine
        {
            OrganizationId = organizationId,
            JournalVoucherId = voucher.Id,
            ChartOfAccountId = creditAccount.Id,
            Side = JournalEntrySide.Credit,
            Amount = amount
        };
        voucher.Lines = [debitLine, creditLine];
        var posting = new JournalPosting
        {
            OrganizationId = organizationId,
            JournalVoucherId = voucher.Id,
            PostingDate = postingDate,
            PostedAt = DateTimeOffset.UtcNow,
            PostedById = Guid.NewGuid(),
            IdempotencyKey = Guid.NewGuid()
        };
        posting.Entries =
        [
            new JournalLedgerEntry
            {
                OrganizationId = organizationId,
                JournalPostingId = posting.Id,
                JournalVoucherLineId = debitLine.Id,
                ChartOfAccountId = debitAccount.Id,
                Side = JournalEntrySide.Debit,
                Amount = amount
            },
            new JournalLedgerEntry
            {
                OrganizationId = organizationId,
                JournalPostingId = posting.Id,
                JournalVoucherLineId = creditLine.Id,
                ChartOfAccountId = creditAccount.Id,
                Side = JournalEntrySide.Credit,
                Amount = amount
            }
        ];
        voucher.Posting = posting;
        db.JournalVouchers.Add(voucher);
    }

    private static ChartOfAccount CreateAccount(
        Guid organizationId,
        string code,
        string name,
        ChartAccountType accountType,
        NormalBalance normalBalance) =>
        new()
        {
            OrganizationId = organizationId,
            Code = code,
            Name = name,
            AccountType = accountType,
            NormalBalance = normalBalance,
            AllowDirectPosting = true
        };

    private static CredoraDbContext CreateDbContext(
        DbContextOptions<CredoraDbContext> options,
        TestOrganizationContext organizationContext) =>
        new(options, organizationContext, organizationContext, new EphemeralDataProtectionProvider());

    private sealed class TestOrganizationContext(Guid organizationId) :
        IOrganizationContext,
        ICurrentActorContext
    {
        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => true;
        public Guid? UserId => null;
    }
}
