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

public sealed class AccountBalancesTests
{
    [Fact]
    public async Task GetCalculatesOpeningPeriodAndClosingBalances()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var cash = CreateAccount(organizationId, "100", "Cash", ChartAccountType.Asset, NormalBalance.Debit);
        var capital = CreateAccount(organizationId, "300", "Capital", ChartAccountType.Equity, NormalBalance.Credit);

        await using (var db = CreateDbContext(options, context))
        {
            db.Organizations.Add(new Organization
            {
                Id = organizationId,
                Code = $"ORG-{organizationId:N}",
                Name = "Balance organization",
                CurrencyCode = "BDT"
            });
            db.ChartOfAccounts.AddRange(cash, capital);
            AddPostedVoucher(db, organizationId, cash, capital, new DateOnly(2026, 1, 1), 100m);
            AddPostedVoucher(db, organizationId, cash, capital, new DateOnly(2026, 3, 1), 25m);
            await db.SaveChangesAsync();
        }

        await using var queryDb = CreateDbContext(options, context);
        var result = await new AccountBalancesController(queryDb, context).Get(
            new DateOnly(2026, 2, 1),
            new DateOnly(2026, 3, 31),
            null,
            CancellationToken.None);
        var response = Assert.IsType<AccountBalanceResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        var cashRow = Assert.Single(response.Rows, row => row.AccountCode == "100");
        Assert.Equal("100", cashRow.OpeningBalance);
        Assert.Equal("25", cashRow.PeriodDebits);
        Assert.Equal("0", cashRow.PeriodCredits);
        Assert.Equal("125", cashRow.ClosingBalance);
        var capitalRow = Assert.Single(response.Rows, row => row.AccountCode == "300");
        Assert.Equal("100", capitalRow.OpeningBalance);
        Assert.Equal("125", capitalRow.ClosingBalance);
    }

    [Fact]
    public async Task GetRejectsInvalidRange()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = CreateDbContext(options, context);

        var result = await new AccountBalancesController(db, context).Get(
            new DateOnly(2026, 4, 1),
            new DateOnly(2026, 3, 1),
            null,
            CancellationToken.None);

        Assert.Equal(
            "The start date must be on or before the end date.",
            Assert.IsType<BadRequestObjectResult>(result.Result).Value);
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
            Description = $"Balance posting {postingDate}",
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
        TestOrganizationContext context) =>
        new(options, context, context, new EphemeralDataProtectionProvider());

    private sealed class TestOrganizationContext(Guid organizationId) :
        IOrganizationContext,
        ICurrentActorContext
    {
        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => true;
        public Guid? UserId => null;
    }
}
