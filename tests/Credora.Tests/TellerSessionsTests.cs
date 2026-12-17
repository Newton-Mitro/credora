using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Application.Abstractions;
using Credora.Domain.Loans;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class TellerSessionsTests
{
    [Fact]
    public async Task OpenRecordsOpeningFloatAndAllowsOnlyOneSessionPerTellerDay()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        db.Users.Add(new CredoraUser
        {
            Id = fixture.UserId!.Value,
            DisplayName = "Test Teller"
        });
        await db.SaveChangesAsync();
        var controller = new TellerSessionsController(db, fixture.Context, fixture.Context);

        var opened = await controller.Open(
            new OpenTellerSessionRequest(fixture.BusinessDayId, "125.2500"),
            CancellationToken.None);
        var session = Assert.IsType<TellerSessionResponse>(
            Assert.IsType<OkObjectResult>(opened.Result).Value);
        Assert.Equal("125.25", session.OpeningCash);
        Assert.Equal("BDT", session.CurrencyCode);
        Assert.Equal(fixture.UserId, session.TellerUserId);
        Assert.Equal("Test Teller", session.TellerDisplayName);
        Assert.False(session.IsClosed);

        var concurrentSession = await controller.Open(
            new OpenTellerSessionRequest(fixture.BusinessDayId, "10"),
            CancellationToken.None);
        Assert.Equal(
            "Close your current teller session before opening another.",
            Assert.IsType<ConflictObjectResult>(concurrentSession.Result).Value);

        var closed = Assert.IsType<TellerSessionResponse>(
            Assert.IsType<OkObjectResult>((await controller.Close(
                session.Id,
                new CloseTellerSessionRequest("125.25", null),
                CancellationToken.None)).Result).Value);
        Assert.Equal("125.25", closed.ClosingCash);
        Assert.Equal("0", closed.CashVariance);
        Assert.Null(closed.VarianceReason);
        var history = await controller.GetPaged(
            new PaginationQuery(),
            null,
            CancellationToken.None);
        var page = Assert.IsType<PagedResponse<TellerSessionResponse>>(
            Assert.IsType<OkObjectResult>(history.Result).Value);
        var historySession = Assert.Single(page.Items);
        Assert.Equal("125.25", historySession.ClosingCash);
        Assert.Equal("Test Teller", historySession.TellerDisplayName);
        var duplicateSession = await controller.Open(
            new OpenTellerSessionRequest(fixture.BusinessDayId, "10"),
            CancellationToken.None);
        Assert.Equal(
            "A teller session has already been recorded for you on this business day.",
            Assert.IsType<ConflictObjectResult>(duplicateSession.Result).Value);
    }

    [Fact]
    public async Task PostedLoanPayoutReducesExpectedCashAndPendingPayoutPreventsSessionClose()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var controller = new TellerSessionsController(db, fixture.Context, fixture.Context);
        var opened = await controller.Open(
            new OpenTellerSessionRequest(fixture.BusinessDayId, "100"),
            CancellationToken.None);
        var session = Assert.IsType<TellerSessionResponse>(
            Assert.IsType<OkObjectResult>(opened.Result).Value);
        var organizationId = fixture.Context.OrganizationId!.Value;

        db.LoanApplicationDisbursementRequests.AddRange(
            new LoanApplicationDisbursementRequest
            {
                OrganizationId = organizationId,
                LoanApplicationId = Guid.NewGuid(),
                IdempotencyKey = Guid.NewGuid(),
                Amount = 25m,
                CurrencyCode = "BDT",
                Channel = LoanDisbursementChannel.TellerCash,
                LoanReceivableAccountId = Guid.NewGuid(),
                FundingAccountId = Guid.NewGuid(),
                TellerSessionId = session.Id,
                Notes = "Posted payout",
                RequestedByUserId = Guid.NewGuid(),
                RequestedAt = DateTimeOffset.UtcNow,
                Status = LoanDisbursementRequestStatus.Posted,
                ResolvedAt = DateTimeOffset.UtcNow,
                ResolvedByUserId = Guid.NewGuid(),
                JournalPostingId = Guid.NewGuid()
            },
            new LoanApplicationDisbursementRequest
            {
                OrganizationId = organizationId,
                LoanApplicationId = Guid.NewGuid(),
                IdempotencyKey = Guid.NewGuid(),
                Amount = 10m,
                CurrencyCode = "BDT",
                Channel = LoanDisbursementChannel.TellerCash,
                LoanReceivableAccountId = Guid.NewGuid(),
                FundingAccountId = Guid.NewGuid(),
                TellerSessionId = session.Id,
                Notes = "Pending payout",
                RequestedByUserId = Guid.NewGuid(),
                RequestedAt = DateTimeOffset.UtcNow,
                Status = LoanDisbursementRequestStatus.Pending
            });
        await db.SaveChangesAsync();

        var page = Assert.IsType<PagedResponse<TellerSessionResponse>>(
            Assert.IsType<OkObjectResult>((await controller.GetPaged(
                new PaginationQuery(),
                null,
                CancellationToken.None)).Result).Value);
        Assert.Equal("75", Assert.Single(page.Items).ExpectedClosingCash);

        var close = await controller.Close(
            session.Id,
            new CloseTellerSessionRequest("75", null),
            CancellationToken.None);
        Assert.Equal(
            "Resolve pending loan disbursement requests before closing this teller session.",
            Assert.IsType<ConflictObjectResult>(close.Result).Value);
    }

    [Fact]
    public async Task SessionCannotOpenOnClosedDayAndBusinessDayCannotCloseWithOpenSession()
    {
        var fixture = await CreateFixtureAsync();
        Guid sessionId;
        await using (var db = CreateDbContext(fixture.Options, fixture.Context))
        {
            var controller = new TellerSessionsController(db, fixture.Context, fixture.Context);
            var opened = await controller.Open(
                new OpenTellerSessionRequest(fixture.BusinessDayId, "50"),
                CancellationToken.None);
            sessionId = Assert.IsType<TellerSessionResponse>(
                Assert.IsType<OkObjectResult>(opened.Result).Value).Id;

            var closeDay = await new BranchBusinessDaysController(
                db,
                fixture.Context,
                fixture.Context).Close(
                fixture.BusinessDayId,
                new CloseBranchBusinessDayRequest(null),
                CancellationToken.None);
            Assert.Equal(
                "Close all teller sessions before closing the branch business day.",
                Assert.IsType<ConflictObjectResult>(closeDay).Value);

            Assert.IsType<OkObjectResult>((await controller.Close(
                sessionId,
                new CloseTellerSessionRequest("50", null),
                CancellationToken.None)).Result);
            Assert.IsType<NoContentResult>(await new BranchBusinessDaysController(
                db,
                fixture.Context,
                fixture.Context).Close(
                fixture.BusinessDayId,
                new CloseBranchBusinessDayRequest(null),
                CancellationToken.None));
        }

        var closedDayContext = new TestOrganizationContext(
            fixture.Context.OrganizationId!.Value,
            Guid.NewGuid());
        await using var closedDayDb = CreateDbContext(fixture.Options, closedDayContext);
        var cannotOpen = await new TellerSessionsController(
            closedDayDb,
            closedDayContext,
            closedDayContext).Open(
            new OpenTellerSessionRequest(fixture.BusinessDayId, "10"),
            CancellationToken.None);
        Assert.IsType<ConflictObjectResult>(cannotOpen.Result);
    }

    [Fact]
    public async Task OnlyTheTellerCanCloseTheirSession()
    {
        var fixture = await CreateFixtureAsync();
        Guid sessionId;
        await using (var ownerDb = CreateDbContext(fixture.Options, fixture.Context))
        {
            var opened = await new TellerSessionsController(
                ownerDb,
                fixture.Context,
                fixture.Context).Open(
                new OpenTellerSessionRequest(fixture.BusinessDayId, "5"),
                CancellationToken.None);
            sessionId = Assert.IsType<TellerSessionResponse>(
                Assert.IsType<OkObjectResult>(opened.Result).Value).Id;
        }

        var supervisorContext = new TestOrganizationContext(
            fixture.Context.OrganizationId!.Value,
            Guid.NewGuid());
        await using var supervisorDb = CreateDbContext(fixture.Options, supervisorContext);
        Assert.IsType<ForbidResult>((await new TellerSessionsController(
            supervisorDb,
            supervisorContext,
            supervisorContext).Close(
            sessionId,
            new CloseTellerSessionRequest("5", null),
            CancellationToken.None)).Result);
    }

    [Fact]
    public async Task OpenRejectsCashWithMoreThanFourDecimalPlaces()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);

        var result = await new TellerSessionsController(
            db,
            fixture.Context,
            fixture.Context).Open(
            new OpenTellerSessionRequest(fixture.BusinessDayId, "0.00001"),
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Empty(await db.TellerSessions.ToListAsync());
    }

    [Fact]
    public async Task CloseRequiresReasonForVarianceAndRecordsShortageOrExcess()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var controller = new TellerSessionsController(db, fixture.Context, fixture.Context);
        var opened = await controller.Open(
            new OpenTellerSessionRequest(fixture.BusinessDayId, "100"),
            CancellationToken.None);
        var sessionId = Assert.IsType<TellerSessionResponse>(
            Assert.IsType<OkObjectResult>(opened.Result).Value).Id;

        var missingReason = await controller.Close(
            sessionId,
            new CloseTellerSessionRequest("90", null),
            CancellationToken.None);
        Assert.IsType<BadRequestObjectResult>(missingReason.Result);

        var closed = await controller.Close(
            sessionId,
            new CloseTellerSessionRequest("90", "Cash count shortage"),
            CancellationToken.None);
        var response = Assert.IsType<TellerSessionResponse>(
            Assert.IsType<OkObjectResult>(closed.Result).Value);
        Assert.Equal("100", response.ExpectedClosingCash);
        Assert.Equal("90", response.ClosingCash);
        Assert.Equal("-10", response.CashVariance);
        Assert.Equal("Cash count shortage", response.VarianceReason);
    }

    [Fact]
    public async Task CloseRejectsCashCountsWithMoreThanFourDecimalPlaces()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var controller = new TellerSessionsController(db, fixture.Context, fixture.Context);
        var opened = await controller.Open(
            new OpenTellerSessionRequest(fixture.BusinessDayId, "100"),
            CancellationToken.None);
        var sessionId = Assert.IsType<TellerSessionResponse>(
            Assert.IsType<OkObjectResult>(opened.Result).Value).Id;

        var result = await controller.Close(
            sessionId,
            new CloseTellerSessionRequest("10.00001", null),
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.False((await db.TellerSessions.SingleAsync()).IsClosed);
    }

    [Fact]
    public async Task TellerTransferReservesCashAndChangesExpectedBalancesAfterRecipientAcceptance()
    {
        var fixture = await CreateFixtureAsync();
        Guid fromSessionId;
        await using (var fromDb = CreateDbContext(fixture.Options, fixture.Context))
        {
            var opened = await new TellerSessionsController(
                fromDb,
                fixture.Context,
                fixture.Context).Open(
                new OpenTellerSessionRequest(fixture.BusinessDayId, "100"),
                CancellationToken.None);
            fromSessionId = Assert.IsType<TellerSessionResponse>(
                Assert.IsType<OkObjectResult>(opened.Result).Value).Id;
        }

        var receiverContext = new TestOrganizationContext(
            fixture.Context.OrganizationId!.Value,
            Guid.NewGuid());
        Guid toSessionId;
        await using (var toDb = CreateDbContext(fixture.Options, receiverContext))
        {
            var opened = await new TellerSessionsController(
                toDb,
                receiverContext,
                receiverContext).Open(
                new OpenTellerSessionRequest(fixture.BusinessDayId, "20"),
                CancellationToken.None);
            toSessionId = Assert.IsType<TellerSessionResponse>(
                Assert.IsType<OkObjectResult>(opened.Result).Value).Id;
        }

        Guid transferId;
        await using (var fromDb = CreateDbContext(fixture.Options, fixture.Context))
        {
            var fromController = new TellerSessionsController(
                fromDb,
                fixture.Context,
                fixture.Context);
            var requested = await fromController.CreateCashTransfer(
                new CreateTellerCashTransferRequest(fromSessionId, toSessionId, "30", "Till balancing"),
                CancellationToken.None);
            var transfer = Assert.IsType<TellerCashTransferResponse>(
                Assert.IsType<OkObjectResult>(requested.Result).Value);
            transferId = transfer.Id;
            Assert.Equal("Pending", transfer.Status);

            var overReserved = await fromController.CreateCashTransfer(
                new CreateTellerCashTransferRequest(fromSessionId, toSessionId, "71", "Over limit"),
                CancellationToken.None);
            Assert.Equal(
                "The transfer amount exceeds the teller's available cash.",
                Assert.IsType<ConflictObjectResult>(overReserved.Result).Value);

            var pendingClose = await fromController.Close(
                fromSessionId,
                new CloseTellerSessionRequest("100", null),
                CancellationToken.None);
            Assert.Equal(
                "Resolve pending cash transfers before closing this teller session.",
                Assert.IsType<ConflictObjectResult>(pendingClose.Result).Value);
            Assert.IsType<ForbidResult>(
                await fromController.AcceptCashTransfer(transferId, CancellationToken.None));
        }

        await using (var receiverDb = CreateDbContext(fixture.Options, receiverContext))
        {
            var receiverController = new TellerSessionsController(
                receiverDb,
                receiverContext,
                receiverContext);
            var pendingClose = await receiverController.Close(
                toSessionId,
                new CloseTellerSessionRequest("20", null),
                CancellationToken.None);
            Assert.Equal(
                "Resolve pending cash transfers before closing this teller session.",
                Assert.IsType<ConflictObjectResult>(pendingClose.Result).Value);
            var transfers = await receiverController.GetCashTransfersPaged(
                new PaginationQuery(),
                null,
                CancellationToken.None);
            var transferPage = Assert.IsType<PagedResponse<TellerCashTransferResponse>>(
                Assert.IsType<OkObjectResult>(transfers.Result).Value);
            Assert.Equal("Pending", Assert.Single(transferPage.Items).Status);
        }

        await using (var fromDb = CreateDbContext(fixture.Options, fixture.Context))
        {
            var page = Assert.IsType<PagedResponse<TellerSessionResponse>>(
                Assert.IsType<OkObjectResult>((
                    await new TellerSessionsController(
                        fromDb,
                        fixture.Context,
                        fixture.Context).GetPaged(
                        new PaginationQuery(),
                        null,
                        CancellationToken.None)).Result).Value);
            Assert.Equal(
                "100",
                Assert.Single(page.Items, x => x.Id == fromSessionId).ExpectedClosingCash);
        }

        await using (var receiverDb = CreateDbContext(fixture.Options, receiverContext))
        {
            var accepted = await new TellerSessionsController(
                receiverDb,
                receiverContext,
                receiverContext).AcceptCashTransfer(transferId, CancellationToken.None);
            Assert.IsType<NoContentResult>(accepted);
        }

        await using (var fromDb = CreateDbContext(fixture.Options, fixture.Context))
        {
            var page = Assert.IsType<PagedResponse<TellerSessionResponse>>(
                Assert.IsType<OkObjectResult>((
                    await new TellerSessionsController(
                        fromDb,
                        fixture.Context,
                        fixture.Context).GetPaged(
                        new PaginationQuery(),
                        null,
                        CancellationToken.None)).Result).Value);
            Assert.Equal(
                "70",
                Assert.Single(page.Items, x => x.Id == fromSessionId).ExpectedClosingCash);
            Assert.Equal(
                "50",
                Assert.Single(page.Items, x => x.Id == toSessionId).ExpectedClosingCash);
        }

        await using (var receiverDb = CreateDbContext(fixture.Options, receiverContext))
        {
            var closed = await new TellerSessionsController(
                receiverDb,
                receiverContext,
                receiverContext).Close(
                toSessionId,
                new CloseTellerSessionRequest("50", null),
                CancellationToken.None);
            Assert.IsType<OkObjectResult>(closed.Result);
        }
        await using (var fromDb = CreateDbContext(fixture.Options, fixture.Context))
        {
            var closed = await new TellerSessionsController(
                fromDb,
                fixture.Context,
                fixture.Context).Close(
                fromSessionId,
                new CloseTellerSessionRequest("70", null),
                CancellationToken.None);
            Assert.IsType<OkObjectResult>(closed.Result);
        }
    }

    [Fact]
    public async Task SenderCanCancelPendingTransferAndReleaseReservedCash()
    {
        var fixture = await CreateFixtureAsync();
        Guid fromSessionId;
        await using (var fromDb = CreateDbContext(fixture.Options, fixture.Context))
        {
            var opened = await new TellerSessionsController(
                fromDb,
                fixture.Context,
                fixture.Context).Open(
                new OpenTellerSessionRequest(fixture.BusinessDayId, "100"),
                CancellationToken.None);
            fromSessionId = Assert.IsType<TellerSessionResponse>(
                Assert.IsType<OkObjectResult>(opened.Result).Value).Id;
        }

        var receiverContext = new TestOrganizationContext(
            fixture.Context.OrganizationId!.Value,
            Guid.NewGuid());
        Guid toSessionId;
        await using (var toDb = CreateDbContext(fixture.Options, receiverContext))
        {
            var opened = await new TellerSessionsController(
                toDb,
                receiverContext,
                receiverContext).Open(
                new OpenTellerSessionRequest(fixture.BusinessDayId, "0"),
                CancellationToken.None);
            toSessionId = Assert.IsType<TellerSessionResponse>(
                Assert.IsType<OkObjectResult>(opened.Result).Value).Id;
        }

        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var controller = new TellerSessionsController(db, fixture.Context, fixture.Context);
        var created = await controller.CreateCashTransfer(
            new CreateTellerCashTransferRequest(fromSessionId, toSessionId, "100", "Till balancing"),
            CancellationToken.None);
        var transferId = Assert.IsType<TellerCashTransferResponse>(
            Assert.IsType<OkObjectResult>(created.Result).Value).Id;

        Assert.IsType<NoContentResult>(
            await controller.CancelCashTransfer(transferId, CancellationToken.None));

        var replacement = await controller.CreateCashTransfer(
            new CreateTellerCashTransferRequest(fromSessionId, toSessionId, "100", "Reissued transfer"),
            CancellationToken.None);
        Assert.IsType<OkObjectResult>(replacement.Result);
    }

    private static async Task<TellerFixture> CreateFixtureAsync()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId, Guid.NewGuid());
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var branch = new Branch
        {
            OrganizationId = organizationId,
            Code = "MAIN",
            Name = "Main branch",
            IsActive = true
        };
        var businessDay = new BranchBusinessDay
        {
            OrganizationId = organizationId,
            BranchId = branch.Id,
            BusinessDate = new DateOnly(2026, 3, 10),
            OpenedAt = DateTimeOffset.UtcNow
        };
        await using var db = CreateDbContext(options, context);
        db.Organizations.Add(new Organization
        {
            Id = organizationId,
            Code = $"ORG-{organizationId:N}",
            Name = "Teller session organization",
            CurrencyCode = "BDT"
        });
        db.Branches.Add(branch);
        db.BranchBusinessDays.Add(businessDay);
        await db.SaveChangesAsync();
        return new TellerFixture(options, context, businessDay.Id);
    }

    private static CredoraDbContext CreateDbContext(
        DbContextOptions<CredoraDbContext> options,
        TestOrganizationContext context) =>
        new(options, context, context, new EphemeralDataProtectionProvider());

    private sealed record TellerFixture(
        DbContextOptions<CredoraDbContext> Options,
        TestOrganizationContext Context,
        Guid BusinessDayId)
    {
        public Guid? UserId => Context.UserId;
    }

    private sealed class TestOrganizationContext(Guid organizationId, Guid? userId) :
        IOrganizationContext,
        ICurrentActorContext
    {
        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => true;
        public Guid? UserId => userId;
    }
}
