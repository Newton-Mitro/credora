using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Application.Abstractions;
using Credora.Domain.Accounting;
using Credora.Domain.Customers;
using Credora.Domain.Deposits;
using Credora.Domain.Loans;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class DepositCashTransactionsTests
{
    [Fact]
    public async Task CashDepositRequiresCheckerAndPostsBalancedLedgerAndCashMovement()
    {
        var fixture = await CreateFixtureAsync();
        Guid transactionId;
        await using (var makerDb = CreateDbContext(fixture.Options, fixture.MakerContext))
        {
            var controller = new DepositCashTransactionsController(
                makerDb,
                fixture.MakerContext,
                fixture.MakerContext);
            var created = await controller.Create(
                new CreateDepositCashTransactionRequest(
                    fixture.TellerSessionId,
                    fixture.DepositAccountId,
                    DepositCashTransactionType.Deposit,
                    "25.125",
                    Guid.NewGuid(),
                    "  Counter deposit  "),
                CancellationToken.None);
            var response = Assert.IsType<DepositCashTransactionResponse>(
                Assert.IsType<OkObjectResult>(created.Result).Value);
            transactionId = response.Id;
            Assert.Equal(fixture.TellerSessionId, response.TellerSessionId);
            Assert.Equal(fixture.MakerContext.UserId, response.TellerUserId);
            Assert.Equal(DepositCashTransactionStatus.PendingApproval, response.Status);
            Assert.Equal("Counter deposit", response.Notes);

            var sessionPage = await new TellerSessionsController(
                makerDb,
                fixture.MakerContext,
                fixture.MakerContext).GetPaged(new PaginationQuery(), null, CancellationToken.None);
            var session = Assert.Single(Assert.IsType<PagedResponse<TellerSessionResponse>>(
                Assert.IsType<OkObjectResult>(sessionPage.Result).Value).Items);
            Assert.Equal("100", session.ExpectedClosingCash);
        }

        await using (var makerDb = CreateDbContext(fixture.Options, fixture.MakerContext))
        {
            var selfApproval = await new DepositCashTransactionsController(
                makerDb,
                fixture.MakerContext,
                fixture.MakerContext).Approve(transactionId, CancellationToken.None);
            Assert.Equal(
                "The staff member who recorded the transaction cannot approve it.",
                Assert.IsType<ConflictObjectResult>(selfApproval.Result).Value);
        }

        await using (var checkerDb = CreateDbContext(fixture.Options, fixture.CheckerContext))
        {
            var controller = new DepositCashTransactionsController(
                checkerDb,
                fixture.CheckerContext,
                fixture.CheckerContext);
            var approved = await controller.Approve(transactionId, CancellationToken.None);
            var response = Assert.IsType<DepositCashTransactionResponse>(
                Assert.IsType<OkObjectResult>(approved.Result).Value);
            Assert.Equal(DepositCashTransactionStatus.Posted, response.Status);
            Assert.NotNull(response.JournalPostingId);

            var voucher = await checkerDb.JournalVouchers
                .Include(x => x.Lines)
                .Include(x => x.Posting)
                .ThenInclude(x => x!.Entries)
                .SingleAsync();
            Assert.Equal(JournalVoucherStatus.Posted, voucher.Status);
            Assert.Equal(2, voucher.Posting!.Entries.Count);
            Assert.Equal(25.125m, voucher.Posting.Entries
                .Where(x => x.Side == JournalEntrySide.Debit)
                .Sum(x => x.Amount));
            Assert.Equal(25.125m, voucher.Posting.Entries
                .Where(x => x.Side == JournalEntrySide.Credit)
                .Sum(x => x.Amount));

            var accountPage = await new DepositAccountsController(
                checkerDb,
                fixture.CheckerContext,
                fixture.CheckerContext).GetPaged(
                new PaginationQuery(),
                null,
                CancellationToken.None);
            var account = Assert.Single(Assert.IsType<PagedResponse<DepositAccountResponse>>(
                Assert.IsType<OkObjectResult>(accountPage.Result).Value).Items);
            Assert.Equal(25.125m, account.CurrentBalance);
        }

        await using var verifyDb = CreateDbContext(fixture.Options, fixture.MakerContext);
        var updatedSessionPage = await new TellerSessionsController(
            verifyDb,
            fixture.MakerContext,
            fixture.MakerContext).GetPaged(new PaginationQuery(), null, CancellationToken.None);
        var updatedSession = Assert.Single(Assert.IsType<PagedResponse<TellerSessionResponse>>(
            Assert.IsType<OkObjectResult>(updatedSessionPage.Result).Value).Items);
        Assert.Equal("125.125", updatedSession.ExpectedClosingCash);
    }

    [Fact]
    public async Task RejectedCashTransactionDoesNotChangeAccountBalanceOrCreatePosting()
    {
        var fixture = await CreateFixtureAsync();
        Guid transactionId;
        await using (var makerDb = CreateDbContext(fixture.Options, fixture.MakerContext))
        {
            var created = await new DepositCashTransactionsController(
                makerDb,
                fixture.MakerContext,
                fixture.MakerContext).Create(
                new CreateDepositCashTransactionRequest(
                    fixture.TellerSessionId,
                    fixture.DepositAccountId,
                    DepositCashTransactionType.Deposit,
                    "20",
                    Guid.NewGuid(),
                    null),
                CancellationToken.None);
            transactionId = Assert.IsType<DepositCashTransactionResponse>(
                Assert.IsType<OkObjectResult>(created.Result).Value).Id;
        }

        await using var checkerDb = CreateDbContext(fixture.Options, fixture.CheckerContext);
        var rejected = await new DepositCashTransactionsController(
            checkerDb,
            fixture.CheckerContext,
            fixture.CheckerContext).Reject(
            transactionId,
            new RejectDepositCashTransactionRequest("  Receipt details do not match.  "),
            CancellationToken.None);
        var response = Assert.IsType<DepositCashTransactionResponse>(
            Assert.IsType<OkObjectResult>(rejected.Result).Value);
        Assert.Equal(DepositCashTransactionStatus.Rejected, response.Status);
        Assert.Equal("Receipt details do not match.", response.RejectionReason);
        Assert.Empty(await checkerDb.JournalVouchers.ToListAsync());
    }

    [Fact]
    public async Task CashWithdrawalDebitsDepositLiabilityAndReducesTellerExpectedCash()
    {
        var fixture = await CreateFixtureAsync(50m);
        Guid transactionId;
        await using (var makerDb = CreateDbContext(fixture.Options, fixture.MakerContext))
        {
            var created = await new DepositCashTransactionsController(
                makerDb,
                fixture.MakerContext,
                fixture.MakerContext).Create(
                new CreateDepositCashTransactionRequest(
                    fixture.TellerSessionId,
                    fixture.DepositAccountId,
                    DepositCashTransactionType.Withdrawal,
                    "20",
                    Guid.NewGuid(),
                    null),
                CancellationToken.None);
            transactionId = Assert.IsType<DepositCashTransactionResponse>(
                Assert.IsType<OkObjectResult>(created.Result).Value).Id;
        }

        await using (var checkerDb = CreateDbContext(fixture.Options, fixture.CheckerContext))
        {
            var approved = await new DepositCashTransactionsController(
                checkerDb,
                fixture.CheckerContext,
                fixture.CheckerContext).Approve(transactionId, CancellationToken.None);
            Assert.IsType<OkObjectResult>(approved.Result);
            var voucher = await checkerDb.JournalVouchers
                .Include(x => x.Lines)
                .SingleAsync();
            Assert.Equal(JournalEntrySide.Debit, voucher.Lines.Single(x =>
                x.ChartOfAccountId == fixture.DepositLiabilityAccountId).Side);
            Assert.Equal(JournalEntrySide.Credit, voucher.Lines.Single(x =>
                x.ChartOfAccountId == fixture.CashAccountId).Side);

            var accountPage = await new DepositAccountsController(
                checkerDb,
                fixture.CheckerContext,
                fixture.CheckerContext).GetPaged(new PaginationQuery(), null, CancellationToken.None);
            var account = Assert.Single(Assert.IsType<PagedResponse<DepositAccountResponse>>(
                Assert.IsType<OkObjectResult>(accountPage.Result).Value).Items);
            Assert.Equal(30m, account.CurrentBalance);
        }

        await using var verifyDb = CreateDbContext(fixture.Options, fixture.MakerContext);
        var sessionPage = await new TellerSessionsController(
            verifyDb,
            fixture.MakerContext,
            fixture.MakerContext).GetPaged(new PaginationQuery(), null, CancellationToken.None);
        var session = Assert.Single(Assert.IsType<PagedResponse<TellerSessionResponse>>(
            Assert.IsType<OkObjectResult>(sessionPage.Result).Value).Items);
        Assert.Equal("80", session.ExpectedClosingCash);
    }

    [Fact]
    public async Task CashWithdrawalCannotBeRecordedAgainstActiveCollateralHold()
    {
        var fixture = await CreateFixtureAsync(50m);
        await using var db = CreateDbContext(fixture.Options, fixture.MakerContext);
        db.LoanApplicationCollateral.Add(new LoanApplicationCollateral
        {
            OrganizationId = fixture.MakerContext.OrganizationId!.Value,
            LoanApplicationId = Guid.NewGuid(),
            Source = LoanApplicationCollateralSource.DepositAccount,
            DepositAccountId = fixture.DepositAccountId,
            PledgedAmount = 35m,
            PledgedCurrencyCode = "BDT",
            Type = "Deposit account",
            Description = "DA-TEST"
        });
        await db.SaveChangesAsync();

        var result = await new DepositCashTransactionsController(
            db,
            fixture.MakerContext,
            fixture.MakerContext).Create(
            new CreateDepositCashTransactionRequest(
                fixture.TellerSessionId,
                fixture.DepositAccountId,
                DepositCashTransactionType.Withdrawal,
                "20",
                Guid.NewGuid(),
                null),
            CancellationToken.None);

        Assert.Equal(
            "The withdrawal would breach the account's minimum balance or active collateral hold.",
            Assert.IsType<ConflictObjectResult>(result.Result).Value);
        Assert.Empty(await db.DepositCashTransactions.ToListAsync());
    }

    [Fact]
    public async Task CashWithdrawalCannotBeApprovedIfCollateralHoldWasAddedAfterRecording()
    {
        var fixture = await CreateFixtureAsync(50m);
        Guid transactionId;
        await using (var makerDb = CreateDbContext(fixture.Options, fixture.MakerContext))
        {
            var created = await new DepositCashTransactionsController(
                makerDb,
                fixture.MakerContext,
                fixture.MakerContext).Create(
                new CreateDepositCashTransactionRequest(
                    fixture.TellerSessionId,
                    fixture.DepositAccountId,
                    DepositCashTransactionType.Withdrawal,
                    "20",
                    Guid.NewGuid(),
                    null),
                CancellationToken.None);
            transactionId = Assert.IsType<DepositCashTransactionResponse>(
                Assert.IsType<OkObjectResult>(created.Result).Value).Id;

            makerDb.LoanApplicationCollateral.Add(new LoanApplicationCollateral
            {
                OrganizationId = fixture.MakerContext.OrganizationId!.Value,
                LoanApplicationId = Guid.NewGuid(),
                Source = LoanApplicationCollateralSource.DepositAccount,
                DepositAccountId = fixture.DepositAccountId,
                PledgedAmount = 35m,
                PledgedCurrencyCode = "BDT",
                Type = "Deposit account",
                Description = "DA-TEST"
            });
            await makerDb.SaveChangesAsync();
        }

        await using var checkerDb = CreateDbContext(fixture.Options, fixture.CheckerContext);
        var result = await new DepositCashTransactionsController(
            checkerDb,
            fixture.CheckerContext,
            fixture.CheckerContext).Approve(transactionId, CancellationToken.None);

        Assert.Equal(
            "The approved withdrawal would breach the account's minimum balance or active collateral hold.",
            Assert.IsType<ConflictObjectResult>(result.Result).Value);
        Assert.Equal(
            DepositCashTransactionStatus.PendingApproval,
            (await checkerDb.DepositCashTransactions.SingleAsync()).Status);
    }

    [Fact]
    public async Task TellerCannotCloseWhileCashTransactionAwaitsApproval()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.MakerContext);
        await new DepositCashTransactionsController(db, fixture.MakerContext, fixture.MakerContext).Create(
            new CreateDepositCashTransactionRequest(
                fixture.TellerSessionId,
                fixture.DepositAccountId,
                DepositCashTransactionType.Deposit,
                "10",
                Guid.NewGuid(),
                null),
            CancellationToken.None);

        var closed = await new TellerSessionsController(db, fixture.MakerContext, fixture.MakerContext).Close(
            fixture.TellerSessionId,
            new CloseTellerSessionRequest("100", null),
            CancellationToken.None);
        Assert.Equal(
            "Resolve pending deposit cash transactions before closing this teller session.",
            Assert.IsType<ConflictObjectResult>(closed.Result).Value);
    }

    private static async Task<CashTransactionFixture> CreateFixtureAsync(decimal openingBalance = 0m)
    {
        var organizationId = Guid.NewGuid();
        var makerId = Guid.NewGuid();
        var checkerId = Guid.NewGuid();
        var makerContext = new TestOrganizationContext(organizationId, makerId);
        var checkerContext = new TestOrganizationContext(organizationId, checkerId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var cashAccount = new ChartOfAccount
        {
            OrganizationId = organizationId,
            Code = "100",
            Name = "Cash",
            AccountType = ChartAccountType.Asset,
            NormalBalance = NormalBalance.Debit,
            AllowDirectPosting = true
        };
        var liabilityAccount = new ChartOfAccount
        {
            OrganizationId = organizationId,
            Code = "200",
            Name = "Deposits payable",
            AccountType = ChartAccountType.Liability,
            NormalBalance = NormalBalance.Credit,
            AllowDirectPosting = true
        };
        var branch = new Branch
        {
            OrganizationId = organizationId,
            Code = "MAIN",
            Name = "Main branch",
            CashAccountId = cashAccount.Id,
            IsActive = true
        };
        var businessDay = new BranchBusinessDay
        {
            OrganizationId = organizationId,
            BranchId = branch.Id,
            BusinessDate = new DateOnly(2026, 3, 10),
            OpenedAt = DateTimeOffset.UtcNow
        };
        var session = new TellerSession
        {
            OrganizationId = organizationId,
            BranchBusinessDayId = businessDay.Id,
            TellerUserId = makerId,
            OpenedAt = DateTimeOffset.UtcNow,
            OpeningCash = 100m,
            CurrencyCode = "BDT"
        };
        var customer = new Customer
        {
            OrganizationId = organizationId,
            CustomerType = CustomerType.Individual,
            FirstName = "Test",
            LastName = "Member",
            Status = CustomerStatus.Verified
        };
        var product = new DepositProduct
        {
            OrganizationId = organizationId,
            Code = "SAV",
            Name = "Savings",
            Type = DepositProductType.Savings,
            CurrencyCode = "BDT",
            DepositLiabilityAccountId = liabilityAccount.Id,
            IsActive = true
        };
        var policy = DepositProductPolicyVersion.FromProduct(product, DateTimeOffset.UtcNow.AddDays(-1));
        var account = new DepositAccount
        {
            OrganizationId = organizationId,
            CustomerId = customer.Id,
            DepositProductId = product.Id,
            DepositProductPolicyVersionId = policy.Id,
            AccountReference = "DA-TEST",
            CurrencyCode = "BDT",
            OpeningBalance = openingBalance,
            Product = product,
            PolicyVersion = policy,
            Customer = customer,
            CreatedById = Guid.NewGuid()
        };
        account.RecordOpeningDecision(
            DepositAccountDecision.Approved,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            "Approved for testing.");

        await using var db = CreateDbContext(options, makerContext);
        db.Organizations.Add(new Organization
        {
            Id = organizationId,
            Code = $"ORG-{organizationId:N}",
            Name = "Deposit cash test organization",
            CurrencyCode = "BDT"
        });
        db.ChartOfAccounts.AddRange(cashAccount, liabilityAccount);
        db.Branches.Add(branch);
        db.BranchBusinessDays.Add(businessDay);
        db.TellerSessions.Add(session);
        db.Customers.Add(customer);
        db.DepositProducts.Add(product);
        db.DepositProductPolicyVersions.Add(policy);
        db.DepositAccounts.Add(account);
        db.AccountingPeriods.Add(new AccountingPeriod
        {
            OrganizationId = organizationId,
            Code = "2026-03",
            Name = "March 2026",
            StartDate = new DateOnly(2026, 3, 1),
            EndDate = new DateOnly(2026, 3, 31)
        });
        await db.SaveChangesAsync();

        return new CashTransactionFixture(
            options,
            makerContext,
            checkerContext,
            session.Id,
            account.Id,
            cashAccount.Id,
            liabilityAccount.Id);
    }

    private static CredoraDbContext CreateDbContext(
        DbContextOptions<CredoraDbContext> options,
        TestOrganizationContext context) =>
        new(options, context, context, new EphemeralDataProtectionProvider());

    private sealed record CashTransactionFixture(
        DbContextOptions<CredoraDbContext> Options,
        TestOrganizationContext MakerContext,
        TestOrganizationContext CheckerContext,
        Guid TellerSessionId,
        Guid DepositAccountId,
        Guid CashAccountId,
        Guid DepositLiabilityAccountId);

    private sealed class TestOrganizationContext(Guid organizationId, Guid? userId) :
        IOrganizationContext, ICurrentActorContext
    {
        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => organizationId != Guid.Empty;
        public Guid? UserId => userId;
    }
}
