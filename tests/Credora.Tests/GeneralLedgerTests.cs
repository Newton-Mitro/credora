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

public sealed class GeneralLedgerTests
{
    [Fact]
    public async Task GetPagedFiltersByPostingDateAndSearchWithFilteredTotals()
    {
        var organizationId = Guid.NewGuid();
        var organizationContext = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var cash = new ChartOfAccount
        {
            OrganizationId = organizationId,
            Code = "100",
            Name = "Cash",
            AccountType = ChartAccountType.Asset,
            NormalBalance = NormalBalance.Debit,
            AllowDirectPosting = true
        };
        var capital = new ChartOfAccount
        {
            OrganizationId = organizationId,
            Code = "300",
            Name = "Capital",
            AccountType = ChartAccountType.Equity,
            NormalBalance = NormalBalance.Credit,
            AllowDirectPosting = true
        };
        var voucher = new JournalVoucher
        {
            OrganizationId = organizationId,
            TransactionDate = new DateOnly(2026, 2, 28),
            Description = "Opening cash balance",
            Reference = "OPEN-1",
            CurrencyCode = "BDT",
            Status = JournalVoucherStatus.Posted
        };
        var debitLine = new JournalVoucherLine
        {
            OrganizationId = organizationId,
            JournalVoucherId = voucher.Id,
            ChartOfAccountId = cash.Id,
            Side = JournalEntrySide.Debit,
            Amount = 12.5m
        };
        var creditLine = new JournalVoucherLine
        {
            OrganizationId = organizationId,
            JournalVoucherId = voucher.Id,
            ChartOfAccountId = capital.Id,
            Side = JournalEntrySide.Credit,
            Amount = 12.5m
        };
        voucher.Lines = [debitLine, creditLine];
        var posting = new JournalPosting
        {
            OrganizationId = organizationId,
            JournalVoucherId = voucher.Id,
            PostingDate = new DateOnly(2026, 3, 1),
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
                ChartOfAccountId = cash.Id,
                Side = JournalEntrySide.Debit,
                Amount = debitLine.Amount
            },
            new JournalLedgerEntry
            {
                OrganizationId = organizationId,
                JournalPostingId = posting.Id,
                JournalVoucherLineId = creditLine.Id,
                ChartOfAccountId = capital.Id,
                Side = JournalEntrySide.Credit,
                Amount = creditLine.Amount
            }
        ];
        voucher.Posting = posting;

        await using (var db = CreateDbContext(options, organizationContext))
        {
            db.Organizations.Add(new Organization
            {
                Id = organizationId,
                Code = $"ORG-{organizationId:N}",
                Name = "Ledger test organization",
                CurrencyCode = "BDT"
            });
            db.ChartOfAccounts.AddRange(cash, capital);
            db.JournalVouchers.Add(voucher);
            await db.SaveChangesAsync();
        }

        await using var queryDb = CreateDbContext(options, organizationContext);
        var result = await new GeneralLedgerController(queryDb, organizationContext).GetPaged(
            new PaginationQuery { Search = "100", PageSize = 10 },
            new DateOnly(2026, 3, 1),
            new DateOnly(2026, 3, 31),
            CancellationToken.None);

        var response = Assert.IsType<GeneralLedgerResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        var entry = Assert.Single(response.Entries.Items);
        Assert.Equal("100", entry.AccountCode);
        Assert.Equal("Cash", entry.AccountName);
        Assert.Equal("Debit", entry.Side);
        Assert.Equal("12.5", entry.Amount);
        Assert.Equal("12.5", response.TotalDebits);
        Assert.Equal("0", response.TotalCredits);
    }

    [Fact]
    public async Task GetPagedRejectsAnInvalidDateRange()
    {
        var organizationId = Guid.NewGuid();
        var organizationContext = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = CreateDbContext(options, organizationContext);

        var result = await new GeneralLedgerController(db, organizationContext).GetPaged(
            new PaginationQuery(),
            new DateOnly(2026, 4, 1),
            new DateOnly(2026, 3, 1),
            CancellationToken.None);

        Assert.Equal(
            "The start date must be on or before the end date.",
            Assert.IsType<BadRequestObjectResult>(result.Result).Value);
    }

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
