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

public sealed class JournalVoucherTests
{
    [Fact]
    public async Task CreateStoresBalancedDraftWithoutPosting()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);

        var result = await new JournalVouchersController(db, fixture.Context, fixture.Context).Create(
            CreateRequest(fixture.DebitAccountId, fixture.CreditAccountId, "0.1001"),
            CancellationToken.None);

        var voucher = Assert.IsType<JournalVoucherResponse>(Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(JournalVoucherStatus.Draft, voucher.Status);
        Assert.Equal("BDT", voucher.CurrencyCode);
        Assert.Equal("0.1001", voucher.TotalDebits);
        Assert.Equal("0.1001", voucher.TotalCredits);
        Assert.Equal("Cash", voucher.Lines[0].AccountName);
        Assert.Empty(await db.JournalVouchers.Where(x => x.Status != JournalVoucherStatus.Draft).ToListAsync());
    }

    [Fact]
    public async Task CreateRejectsUnbalancedVoucher()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);

        var result = await new JournalVouchersController(db, fixture.Context, fixture.Context).Create(
            CreateRequest(fixture.DebitAccountId, fixture.CreditAccountId, "10", "9.99"),
            CancellationToken.None);

        Assert.Equal(
            "Journal voucher debits and credits must balance exactly.",
            Assert.IsType<BadRequestObjectResult>(result.Result).Value);
        Assert.Empty(await db.JournalVouchers.ToListAsync());
    }

    [Fact]
    public async Task CreateRejectsAmountsWithMoreThanFourDecimalPlaces()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);

        var result = await new JournalVouchersController(db, fixture.Context, fixture.Context).Create(
            CreateRequest(fixture.DebitAccountId, fixture.CreditAccountId, "0.00001"),
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Empty(await db.JournalVouchers.ToListAsync());
    }

    [Fact]
    public async Task CreateRejectsAccountThatDoesNotAllowDirectPosting()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var nonPostingAccount = CreateAccount(
            fixture.Context.OrganizationId!.Value,
            "150",
            "Asset summary");
        nonPostingAccount.AllowDirectPosting = false;
        db.ChartOfAccounts.Add(nonPostingAccount);
        await db.SaveChangesAsync();

        var result = await new JournalVouchersController(db, fixture.Context, fixture.Context).Create(
            CreateRequest(nonPostingAccount.Id, fixture.CreditAccountId, "10"),
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Empty(await db.JournalVouchers.ToListAsync());
    }

    [Fact]
    public async Task CreateRejectsAccountsFromAnotherOrganization()
    {
        var fixture = await CreateFixtureAsync();
        var otherOrganizationId = Guid.NewGuid();
        var otherContext = new TestOrganizationContext(otherOrganizationId);
        Guid otherAccountId;
        await using (var otherDb = CreateDbContext(fixture.Options, otherContext))
        {
            otherDb.Organizations.Add(new Organization
            {
                Id = otherOrganizationId,
                Code = $"ORG-{otherOrganizationId:N}",
                Name = "Other organization",
                CurrencyCode = "BDT"
            });
            var otherAccount = CreateAccount(
                otherOrganizationId,
                "200",
                "Other cash");
            otherAccountId = otherAccount.Id;
            otherDb.ChartOfAccounts.Add(otherAccount);
            await otherDb.SaveChangesAsync();
        }

        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var result = await new JournalVouchersController(db, fixture.Context, fixture.Context).Create(
            CreateRequest(fixture.DebitAccountId, fixture.CreditAccountId, otherAccountId),
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Empty(await db.JournalVouchers.ToListAsync());
    }

    [Fact]
    public async Task UpdateAndDiscardOnlyOperateOnDraftVouchers()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var controller = new JournalVouchersController(db, fixture.Context, fixture.Context);
        var created = await controller.Create(
            CreateRequest(fixture.DebitAccountId, fixture.CreditAccountId, "10"),
            CancellationToken.None);
        var voucherId = Assert.IsType<JournalVoucherResponse>(
            Assert.IsType<OkObjectResult>(created.Result).Value).Id;

        var updated = await controller.Update(
            voucherId,
            new UpdateJournalVoucherRequest(
                new DateOnly(2026, 2, 1),
                "Updated opening journal",
                "REF-2",
                CreateLines(fixture.DebitAccountId, fixture.CreditAccountId, "12")),
            CancellationToken.None);

        var updatedVoucher = Assert.IsType<JournalVoucherResponse>(
            Assert.IsType<OkObjectResult>(updated.Result).Value);
        Assert.Equal("Updated opening journal", updatedVoucher.Description);
        Assert.Equal("12", updatedVoucher.TotalDebits);

        Assert.IsType<NoContentResult>(await controller.Delete(voucherId, CancellationToken.None));
        Assert.Empty(await db.JournalVouchers.ToListAsync());
        Assert.Empty(await db.JournalVoucherLines.ToListAsync());
    }

    [Fact]
    public async Task PostCreatesImmutableLedgerEntriesAndIsIdempotent()
    {
        var fixture = await CreateFixtureAsync();
        Guid voucherId;
        await using (var makerDb = CreateDbContext(fixture.Options, fixture.Context))
        {
            makerDb.AccountingPeriods.Add(new AccountingPeriod
            {
                OrganizationId = fixture.Context.OrganizationId!.Value,
                Code = "FY26",
                Name = "Financial year 2026",
                StartDate = new DateOnly(2026, 1, 1),
                EndDate = new DateOnly(2026, 12, 31)
            });
            await makerDb.SaveChangesAsync();

            var createResult = await new JournalVouchersController(
                makerDb,
                fixture.Context,
                fixture.Context).Create(
                CreateRequest(fixture.DebitAccountId, fixture.CreditAccountId, "25.10"),
                CancellationToken.None);
            voucherId = Assert.IsType<JournalVoucherResponse>(
                Assert.IsType<OkObjectResult>(createResult.Result).Value).Id;
        }

        var checkerContext = new TestOrganizationContext(
            fixture.Context.OrganizationId!.Value,
            Guid.NewGuid());
        await using var checkerDb = CreateDbContext(fixture.Options, checkerContext);
        var controller = new JournalVouchersController(checkerDb, checkerContext, checkerContext);
        var request = new PostJournalVoucherRequest(
            new DateOnly(2026, 2, 1),
            Guid.NewGuid());

        var result = await controller.Post(voucherId, request, CancellationToken.None);
        var postedVoucher = Assert.IsType<JournalVoucherResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(JournalVoucherStatus.Posted, postedVoucher.Status);
        Assert.Equal(request.PostingDate, postedVoucher.PostingDate);
        Assert.Equal(checkerContext.UserId, postedVoucher.PostedById);

        var entries = await checkerDb.JournalLedgerEntries.OrderBy(x => x.Side).ToListAsync();
        Assert.Equal(2, entries.Count);
        Assert.Equal(25.10m, entries.Sum(x => x.Side == JournalEntrySide.Debit ? x.Amount : 0));
        Assert.Equal(25.10m, entries.Sum(x => x.Side == JournalEntrySide.Credit ? x.Amount : 0));

        var retry = await controller.Post(voucherId, request, CancellationToken.None);
        Assert.IsType<OkObjectResult>(retry.Result);
        Assert.Equal(2, await checkerDb.JournalLedgerEntries.CountAsync());

        var updateResult = await controller.Update(
            voucherId,
            new UpdateJournalVoucherRequest(
                new DateOnly(2026, 1, 1),
                "Attempted posted edit",
                null,
                CreateLines(fixture.DebitAccountId, fixture.CreditAccountId, "25.10")),
            CancellationToken.None);
        Assert.IsType<ConflictObjectResult>(updateResult.Result);
        Assert.IsType<ConflictObjectResult>(await controller.Delete(voucherId, CancellationToken.None));

        var ledgerEntry = entries[0];
        ledgerEntry.Amount = 99;
        await Assert.ThrowsAsync<InvalidOperationException>(() => checkerDb.SaveChangesAsync());
    }

    [Fact]
    public async Task ReversalCreatesOppositeDraftAndPostsWithoutChangingOriginal()
    {
        var fixture = await CreateFixtureAsync();
        Guid originalVoucherId;
        await using (var makerDb = CreateDbContext(fixture.Options, fixture.Context))
        {
            makerDb.AccountingPeriods.Add(new AccountingPeriod
            {
                OrganizationId = fixture.Context.OrganizationId!.Value,
                Code = "FY26",
                Name = "Financial year 2026",
                StartDate = new DateOnly(2026, 1, 1),
                EndDate = new DateOnly(2026, 12, 31)
            });
            var makerController = new JournalVouchersController(
                makerDb,
                fixture.Context,
                fixture.Context);
            var created = await makerController.Create(
                CreateRequest(fixture.DebitAccountId, fixture.CreditAccountId, "25.10"),
                CancellationToken.None);
            originalVoucherId = Assert.IsType<JournalVoucherResponse>(
                Assert.IsType<OkObjectResult>(created.Result).Value).Id;
            await makerDb.SaveChangesAsync();

            var checkerContext = new TestOrganizationContext(
                fixture.Context.OrganizationId!.Value,
                Guid.NewGuid());
            await using var checkerDb = CreateDbContext(fixture.Options, checkerContext);
            var postResult = await new JournalVouchersController(
                checkerDb,
                checkerContext,
                checkerContext).Post(
                originalVoucherId,
                new PostJournalVoucherRequest(new DateOnly(2026, 2, 1), Guid.NewGuid()),
                CancellationToken.None);
            Assert.IsType<OkObjectResult>(postResult.Result);
        }

        Guid reversalVoucherId;
        await using (var makerDb = CreateDbContext(fixture.Options, fixture.Context))
        {
            var reversalResult = await new JournalVouchersController(
                makerDb,
                fixture.Context,
                fixture.Context).CreateReversal(
                originalVoucherId,
                new CreateJournalVoucherReversalRequest(
                    new DateOnly(2026, 2, 2),
                    "Incorrect opening entry"),
                CancellationToken.None);
            var reversal = Assert.IsType<JournalVoucherResponse>(
                Assert.IsType<OkObjectResult>(reversalResult.Result).Value);
            reversalVoucherId = reversal.Id;
            Assert.Equal(JournalVoucherStatus.Draft, reversal.Status);
            Assert.Equal("Incorrect opening entry", reversal.ReversalReason);
            Assert.Equal(originalVoucherId, reversal.ReversalOfVoucherId);
            Assert.Contains(reversal.Lines, line =>
                line.ChartOfAccountId == fixture.DebitAccountId &&
                line.Side == JournalEntrySide.Credit &&
                line.Amount == "25.1");
            Assert.Contains(reversal.Lines, line =>
                line.ChartOfAccountId == fixture.CreditAccountId &&
                line.Side == JournalEntrySide.Debit &&
                line.Amount == "25.1");

            var duplicate = await new JournalVouchersController(
                makerDb,
                fixture.Context,
                fixture.Context).CreateReversal(
                originalVoucherId,
                new CreateJournalVoucherReversalRequest(
                    new DateOnly(2026, 2, 2),
                    "Duplicate reversal"),
                CancellationToken.None);
            Assert.IsType<ConflictObjectResult>(duplicate.Result);
        }

        var reversalCheckerContext = new TestOrganizationContext(
            fixture.Context.OrganizationId!.Value,
            Guid.NewGuid());
        await using var reversalCheckerDb = CreateDbContext(fixture.Options, reversalCheckerContext);
        var postedReversal = await new JournalVouchersController(
            reversalCheckerDb,
            reversalCheckerContext,
            reversalCheckerContext).Post(
            reversalVoucherId,
            new PostJournalVoucherRequest(new DateOnly(2026, 2, 3), Guid.NewGuid()),
            CancellationToken.None);
        Assert.IsType<OkObjectResult>(postedReversal.Result);
        Assert.Equal(
            JournalVoucherStatus.Posted,
            await reversalCheckerDb.JournalVouchers
                .Where(x => x.Id == reversalVoucherId)
                .Select(x => x.Status)
                .SingleAsync());
        Assert.Equal(
            4,
            await reversalCheckerDb.JournalLedgerEntries.CountAsync());
    }

    [Fact]
    public async Task PostRejectsTheVoucherMaker()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var controller = new JournalVouchersController(db, fixture.Context, fixture.Context);
        var created = await controller.Create(
            CreateRequest(fixture.DebitAccountId, fixture.CreditAccountId, "10"),
            CancellationToken.None);
        var voucherId = Assert.IsType<JournalVoucherResponse>(
            Assert.IsType<OkObjectResult>(created.Result).Value).Id;

        var result = await controller.Post(
            voucherId,
            new PostJournalVoucherRequest(new DateOnly(2026, 2, 1), Guid.NewGuid()),
            CancellationToken.None);

        Assert.Equal(
            "The staff member who created the voucher cannot post it.",
            Assert.IsType<ConflictObjectResult>(result.Result).Value);
        Assert.Empty(await db.JournalLedgerEntries.ToListAsync());
    }

    [Fact]
    public async Task PostRequiresAnOpenPeriodForThePostingDate()
    {
        var fixture = await CreateFixtureAsync();
        Guid voucherId;
        await using (var makerDb = CreateDbContext(fixture.Options, fixture.Context))
        {
            var created = await new JournalVouchersController(
                makerDb,
                fixture.Context,
                fixture.Context).Create(
                CreateRequest(fixture.DebitAccountId, fixture.CreditAccountId, "10"),
                CancellationToken.None);
            voucherId = Assert.IsType<JournalVoucherResponse>(
                Assert.IsType<OkObjectResult>(created.Result).Value).Id;
        }

        var checkerContext = new TestOrganizationContext(
            fixture.Context.OrganizationId!.Value,
            Guid.NewGuid());
        await using var checkerDb = CreateDbContext(fixture.Options, checkerContext);
        var result = await new JournalVouchersController(checkerDb, checkerContext, checkerContext).Post(
            voucherId,
            new PostJournalVoucherRequest(new DateOnly(2026, 2, 1), Guid.NewGuid()),
            CancellationToken.None);

        Assert.Equal(
            "The posting date must fall within an open accounting period.",
            Assert.IsType<ConflictObjectResult>(result.Result).Value);
        Assert.Empty(await checkerDb.JournalLedgerEntries.ToListAsync());
        Assert.Equal(JournalVoucherStatus.Draft, await checkerDb.JournalVouchers
            .Where(x => x.Id == voucherId)
            .Select(x => x.Status)
            .SingleAsync());
    }

    [Fact]
    public void VoucherLinesUseFixedPrecisionAndOrganizationScopedForeignKeys()
    {
        var context = new TestOrganizationContext(Guid.NewGuid());
        using var db = CreateDbContext(
            new DbContextOptionsBuilder<CredoraDbContext>().UseInMemoryDatabase(Guid.NewGuid().ToString()).Options,
            context);
        var lineEntity = db.Model.FindEntityType(typeof(JournalVoucherLine))!;
        var amount = lineEntity.FindProperty(nameof(JournalVoucherLine.Amount))!;
        var foreignKeys = lineEntity.GetForeignKeys().ToList();

        Assert.Equal(18, amount.GetPrecision());
        Assert.Equal(4, amount.GetScale());
        Assert.Contains(foreignKeys, foreignKey =>
            foreignKey.Properties.Select(property => property.Name)
                .SequenceEqual([nameof(JournalVoucherLine.ChartOfAccountId), nameof(JournalVoucherLine.OrganizationId)]) &&
            foreignKey.PrincipalKey.Properties.Select(property => property.Name)
                .SequenceEqual([nameof(ChartOfAccount.Id), nameof(ChartOfAccount.OrganizationId)]));
        Assert.Contains(foreignKeys, foreignKey =>
            foreignKey.Properties.Select(property => property.Name)
                .SequenceEqual([nameof(JournalVoucherLine.JournalVoucherId), nameof(JournalVoucherLine.OrganizationId)]) &&
            foreignKey.PrincipalKey.Properties.Select(property => property.Name)
                .SequenceEqual([nameof(JournalVoucher.Id), nameof(JournalVoucher.OrganizationId)]));
    }

    private static async Task<JournalFixture> CreateFixtureAsync()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId, Guid.NewGuid());
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = CreateDbContext(options, context);
        var debitAccount = CreateAccount(organizationId, "100", "Cash");
        var creditAccount = CreateAccount(organizationId, "300", "Capital");
        db.Organizations.Add(new Organization
        {
            Id = organizationId,
            Code = $"ORG-{organizationId:N}",
            Name = "Test organization",
            CurrencyCode = "BDT"
        });
        db.ChartOfAccounts.AddRange(debitAccount, creditAccount);
        await db.SaveChangesAsync();
        return new JournalFixture(options, context, debitAccount.Id, creditAccount.Id);
    }

    private static ChartOfAccount CreateAccount(Guid organizationId, string code, string name) =>
        new()
        {
            OrganizationId = organizationId,
            Code = code,
            Name = name,
            AccountType = ChartAccountType.Asset,
            NormalBalance = NormalBalance.Debit,
            AllowDirectPosting = true
        };

    private static CreateJournalVoucherRequest CreateRequest(
        Guid debitAccountId,
        Guid creditAccountId,
        string amount,
        string? creditAmount = null) =>
        new(
            new DateOnly(2026, 1, 1),
            "Opening journal",
            "REF-1",
            CreateLines(debitAccountId, creditAccountId, amount, creditAmount));

    private static CreateJournalVoucherRequest CreateRequest(
        Guid debitAccountId,
        Guid creditAccountId,
        Guid otherAccountId) =>
        new(
            new DateOnly(2026, 1, 1),
            "Opening journal",
            "REF-1",
            CreateCrossOrganizationLines(debitAccountId, creditAccountId, otherAccountId));

    private static IReadOnlyList<JournalVoucherLineRequest> CreateCrossOrganizationLines(
        Guid debitAccountId,
        Guid creditAccountId,
        Guid otherAccountId) =>
    [
        new JournalVoucherLineRequest(debitAccountId, JournalEntrySide.Debit, "2", null),
        new JournalVoucherLineRequest(creditAccountId, JournalEntrySide.Credit, "1", null),
        new JournalVoucherLineRequest(otherAccountId, JournalEntrySide.Credit, "1", null)
    ];

    private static IReadOnlyList<JournalVoucherLineRequest> CreateLines(
        Guid debitAccountId,
        Guid creditAccountId,
        string amount,
        string? creditAmount = null) =>
    [
        new JournalVoucherLineRequest(debitAccountId, JournalEntrySide.Debit, amount, null),
        new JournalVoucherLineRequest(creditAccountId, JournalEntrySide.Credit, creditAmount ?? amount, null)
    ];

    private static CredoraDbContext CreateDbContext(
        DbContextOptions<CredoraDbContext> options,
        TestOrganizationContext context) =>
        new(options, context, context, new EphemeralDataProtectionProvider());

    private sealed record JournalFixture(
        DbContextOptions<CredoraDbContext> Options,
        TestOrganizationContext Context,
        Guid DebitAccountId,
        Guid CreditAccountId);

    private sealed class TestOrganizationContext(Guid organizationId, Guid? userId = null) :
        IOrganizationContext,
        ICurrentActorContext
    {
        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => true;
        public Guid? UserId => userId;
    }
}
