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

public sealed class FinancialStatementsTests
{
    [Fact]
    public async Task GetBuildsIncomeStatementAndBalanceSheetFromPostedEntries()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var cash = CreateAccount(organizationId, "100", "Cash", ChartAccountType.Asset);
        var capital = CreateAccount(organizationId, "300", "Capital", ChartAccountType.Equity);
        var income = CreateAccount(organizationId, "400", "Interest income", ChartAccountType.Income);
        var expense = CreateAccount(organizationId, "500", "Operating expense", ChartAccountType.Expense);

        await using (var db = CreateDbContext(options, context))
        {
            db.Organizations.Add(new Organization
            {
                Id = organizationId,
                Code = $"ORG-{organizationId:N}",
                Name = "Statement organization",
                CurrencyCode = "BDT"
            });
            db.ChartOfAccounts.AddRange(cash, capital, income, expense);
            AddPostedVoucher(db, organizationId, cash, capital, new DateOnly(2026, 1, 1), 100m);
            AddPostedVoucher(db, organizationId, cash, income, new DateOnly(2026, 3, 1), 30m);
            AddPostedVoucher(db, organizationId, expense, cash, new DateOnly(2026, 3, 31), 10m);
            await db.SaveChangesAsync();
        }

        await using var queryDb = CreateDbContext(options, context);
        var result = await new FinancialStatementsController(queryDb, context).Get(
            new DateOnly(2026, 3, 1),
            new DateOnly(2026, 3, 31),
            CancellationToken.None);
        var response = Assert.IsType<FinancialStatementResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);

        Assert.Equal("30", response.IncomeStatement.TotalIncome);
        Assert.Equal("10", response.IncomeStatement.TotalExpenses);
        Assert.Equal("20", response.IncomeStatement.NetIncome);
        Assert.Equal("20", response.BalanceSheet.CurrentPeriodNetIncome);
        Assert.Equal("120", response.BalanceSheet.TotalAssets);
        Assert.True(response.BalanceSheet.IsBalanced);
    }

    [Fact]
    public async Task GetRejectsInvalidPeriod()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = CreateDbContext(options, context);

        var result = await new FinancialStatementsController(db, context).Get(
            new DateOnly(2026, 4, 1),
            new DateOnly(2026, 3, 1),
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
        ChartAccountType accountType) =>
        new()
        {
            OrganizationId = organizationId,
            Code = code,
            Name = name,
            AccountType = accountType,
            NormalBalance = accountType is ChartAccountType.Asset or ChartAccountType.Expense
                ? NormalBalance.Debit
                : NormalBalance.Credit,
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
