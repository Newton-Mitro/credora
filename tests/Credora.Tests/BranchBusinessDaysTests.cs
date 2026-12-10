using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Application.Abstractions;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class BranchBusinessDaysTests
{
    [Fact]
    public async Task OpenAllowsOnlyOneOpenDayAndRequiresIncreasingBusinessDates()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var controller = new BranchBusinessDaysController(db, fixture.Context, fixture.Context);
        var firstDate = new DateOnly(2026, 3, 10);

        var opened = await controller.Open(
            new OpenBranchBusinessDayRequest(fixture.BranchId, firstDate),
            CancellationToken.None);
        var firstDay = Assert.IsType<BranchBusinessDayResponse>(
            Assert.IsType<OkObjectResult>(opened.Result).Value);
        Assert.False(firstDay.IsClosed);
        Assert.Equal(fixture.UserId, firstDay.OpenedById);

        var secondWhileOpen = await controller.Open(
            new OpenBranchBusinessDayRequest(fixture.BranchId, firstDate.AddDays(1)),
            CancellationToken.None);
        Assert.Equal(
            "Close the current branch business day before opening another.",
            Assert.IsType<ConflictObjectResult>(secondWhileOpen.Result).Value);

        Assert.IsType<NoContentResult>(await controller.Close(
            firstDay.Id,
            new CloseBranchBusinessDayRequest(null),
            CancellationToken.None));
        var repeatedDate = await controller.Open(
            new OpenBranchBusinessDayRequest(fixture.BranchId, firstDate),
            CancellationToken.None);
        Assert.Equal(
            "A new business day must be later than the branch's most recent business day.",
            Assert.IsType<ConflictObjectResult>(repeatedDate.Result).Value);

        var nextDay = await controller.Open(
            new OpenBranchBusinessDayRequest(fixture.BranchId, firstDate.AddDays(2)),
            CancellationToken.None);
        Assert.IsType<OkObjectResult>(nextDay.Result);
    }

    [Fact]
    public async Task GetPagedIsOrganizationScopedAndCanFilterByBranch()
    {
        var fixture = await CreateFixtureAsync();
        var otherOrganizationId = Guid.NewGuid();
        var otherContext = new TestOrganizationContext(otherOrganizationId, Guid.NewGuid());
        Guid otherBranchId;
        await using (var otherDb = CreateDbContext(fixture.Options, otherContext))
        {
            var otherBranch = CreateBranch(otherOrganizationId, "OTHER", "Other branch");
            otherBranchId = otherBranch.Id;
            otherDb.Organizations.Add(CreateOrganization(otherOrganizationId));
            otherDb.Branches.Add(otherBranch);
            await otherDb.SaveChangesAsync();
            otherDb.BranchBusinessDays.Add(new BranchBusinessDay
            {
                OrganizationId = otherOrganizationId,
                BranchId = otherBranchId,
                BusinessDate = new DateOnly(2026, 3, 10),
                OpenedAt = DateTimeOffset.UtcNow
            });
            await otherDb.SaveChangesAsync();
        }

        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        db.BranchBusinessDays.Add(new BranchBusinessDay
        {
            OrganizationId = fixture.Context.OrganizationId!.Value,
            BranchId = fixture.BranchId,
            BusinessDate = new DateOnly(2026, 3, 10),
            OpenedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var result = await new BranchBusinessDaysController(
            db,
            fixture.Context,
            fixture.Context).GetPaged(
            new PaginationQuery(),
            otherBranchId,
            CancellationToken.None);
        var page = Assert.IsType<PagedResponse<BranchBusinessDayResponse>>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Empty(page.Items);
        Assert.Equal(0, page.TotalCount);
    }

    [Fact]
    public async Task CloseRejectsAnAlreadyClosedDay()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var businessDay = new BranchBusinessDay
        {
            OrganizationId = fixture.Context.OrganizationId!.Value,
            BranchId = fixture.BranchId,
            BusinessDate = new DateOnly(2026, 3, 10),
            OpenedAt = DateTimeOffset.UtcNow,
            IsClosed = true,
            ClosedAt = DateTimeOffset.UtcNow,
            ClosedById = fixture.UserId
        };
        db.BranchBusinessDays.Add(businessDay);
        await db.SaveChangesAsync();

        var result = await new BranchBusinessDaysController(
            db,
            fixture.Context,
            fixture.Context).Close(
            businessDay.Id,
            new CloseBranchBusinessDayRequest(null),
            CancellationToken.None);

        Assert.Equal(
            "This branch business day is already closed.",
            Assert.IsType<ConflictObjectResult>(result).Value);
    }

    [Fact]
    public async Task ClosingBusinessDaySnapshotsAggregateTellerCashAndVariance()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var businessDay = new BranchBusinessDay
        {
            OrganizationId = fixture.Context.OrganizationId!.Value,
            BranchId = fixture.BranchId,
            BusinessDate = new DateOnly(2026, 3, 10),
            OpenedAt = DateTimeOffset.UtcNow
        };
        db.BranchBusinessDays.Add(businessDay);
        db.TellerSessions.AddRange(
            new TellerSession
            {
                OrganizationId = businessDay.OrganizationId,
                BranchBusinessDayId = businessDay.Id,
                TellerUserId = Guid.NewGuid(),
                OpenedAt = DateTimeOffset.UtcNow,
                OpeningCash = 100,
                ClosingCash = 90,
                CashVariance = -10,
                VarianceReason = "Cash shortage",
                CurrencyCode = "BDT",
                ClosedAt = DateTimeOffset.UtcNow,
                ClosedById = fixture.UserId,
                IsClosed = true
            },
            new TellerSession
            {
                OrganizationId = businessDay.OrganizationId,
                BranchBusinessDayId = businessDay.Id,
                TellerUserId = Guid.NewGuid(),
                OpenedAt = DateTimeOffset.UtcNow,
                OpeningCash = 50,
                ClosingCash = 55,
                CashVariance = 5,
                VarianceReason = "Cash excess",
                CurrencyCode = "BDT",
                ClosedAt = DateTimeOffset.UtcNow,
                ClosedById = fixture.UserId,
                IsClosed = true
            });
        await db.SaveChangesAsync();

        var controller = new BranchBusinessDaysController(db, fixture.Context, fixture.Context);
        Assert.IsType<NoContentResult>(
            await controller.Close(
                businessDay.Id,
                new CloseBranchBusinessDayRequest("Reviewed teller cash differences"),
                CancellationToken.None));

        Assert.Equal(150, businessDay.ExpectedCashTotal);
        Assert.Equal(145, businessDay.CountedCashTotal);
        Assert.Equal(-5, businessDay.CashVarianceTotal);
        Assert.Equal(2, businessDay.CashVarianceCount);

        var result = await controller.GetPaged(
            new PaginationQuery(),
            fixture.BranchId,
            CancellationToken.None);
        var page = Assert.IsType<PagedResponse<BranchBusinessDayResponse>>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        var response = Assert.Single(page.Items);
        Assert.Equal("150", response.ExpectedCashTotal);
        Assert.Equal("145", response.CountedCashTotal);
        Assert.Equal("-5", response.CashVarianceTotal);
        Assert.Equal(2, response.CashVarianceCount);
    }

    [Fact]
    public async Task CashVarianceNeedsAcknowledgementFromAnotherStaffMember()
    {
        var fixture = await CreateFixtureAsync();
        await using (var db = CreateDbContext(fixture.Options, fixture.Context))
        {
            var businessDay = new BranchBusinessDay
            {
                OrganizationId = fixture.Context.OrganizationId!.Value,
                BranchId = fixture.BranchId,
                BusinessDate = new DateOnly(2026, 3, 10),
                OpenedAt = DateTimeOffset.UtcNow
            };
            db.BranchBusinessDays.Add(businessDay);
            db.TellerSessions.Add(new TellerSession
            {
                OrganizationId = businessDay.OrganizationId,
                BranchBusinessDayId = businessDay.Id,
                TellerUserId = fixture.UserId!.Value,
                OpenedAt = DateTimeOffset.UtcNow,
                OpeningCash = 100,
                ClosingCash = 90,
                CashVariance = -10,
                VarianceReason = "Cash shortage",
                CurrencyCode = "BDT",
                ClosedAt = DateTimeOffset.UtcNow,
                ClosedById = fixture.UserId,
                IsClosed = true
            });
            await db.SaveChangesAsync();

            var ownerController = new BranchBusinessDaysController(
                db,
                fixture.Context,
                fixture.Context);
            var missingAcknowledgement = await ownerController.Close(
                businessDay.Id,
                new CloseBranchBusinessDayRequest(null),
                CancellationToken.None);
            Assert.Equal(
                "Acknowledge the teller cash variances before closing the branch business day.",
                Assert.IsType<ConflictObjectResult>(missingAcknowledgement).Value);

            var selfAcknowledgement = await ownerController.Close(
                businessDay.Id,
                new CloseBranchBusinessDayRequest("I reviewed my own variance"),
                CancellationToken.None);
            Assert.Equal(
                "A teller cannot acknowledge their own cash variance; another authorized staff member must close the business day.",
                Assert.IsType<ConflictObjectResult>(selfAcknowledgement).Value);
        }

        var reviewerContext = new TestOrganizationContext(
            fixture.Context.OrganizationId!.Value,
            Guid.NewGuid());
        await using var reviewerDb = CreateDbContext(fixture.Options, reviewerContext);
        var reviewerController = new BranchBusinessDaysController(
            reviewerDb,
            reviewerContext,
            reviewerContext);
        var closedDay = await reviewerDb.BranchBusinessDays.SingleAsync();
        Assert.IsType<NoContentResult>(await reviewerController.Close(
            closedDay.Id,
            new CloseBranchBusinessDayRequest("Recount reviewed with teller"),
            CancellationToken.None));
        Assert.Equal("Recount reviewed with teller", closedDay.CashVarianceAcknowledgementReason);
    }

    [Fact]
    public async Task ClosedBusinessDaysCannotBeChanged()
    {
        var fixture = await CreateFixtureAsync();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var businessDay = new BranchBusinessDay
        {
            OrganizationId = fixture.Context.OrganizationId!.Value,
            BranchId = fixture.BranchId,
            BusinessDate = new DateOnly(2026, 3, 10),
            OpenedAt = DateTimeOffset.UtcNow,
            IsClosed = true,
            ClosedAt = DateTimeOffset.UtcNow,
            ClosedById = fixture.UserId
        };
        db.BranchBusinessDays.Add(businessDay);
        await db.SaveChangesAsync();

        businessDay.BusinessDate = businessDay.BusinessDate.AddDays(1);
        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    private static async Task<BranchFixture> CreateFixtureAsync()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId, Guid.NewGuid());
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        var branch = CreateBranch(organizationId, "MAIN", "Main branch");
        await using var db = CreateDbContext(options, context);
        db.Organizations.Add(CreateOrganization(organizationId));
        db.Branches.Add(branch);
        await db.SaveChangesAsync();
        return new BranchFixture(options, context, branch.Id);
    }

    private static Organization CreateOrganization(Guid organizationId) =>
        new()
        {
            Id = organizationId,
            Code = $"ORG-{organizationId:N}",
            Name = "Business day organization",
            CurrencyCode = "BDT"
        };

    private static Branch CreateBranch(Guid organizationId, string code, string name) =>
        new()
        {
            OrganizationId = organizationId,
            Code = code,
            Name = name,
            IsActive = true
        };

    private static CredoraDbContext CreateDbContext(
        DbContextOptions<CredoraDbContext> options,
        TestOrganizationContext context) =>
        new(options, context, context, new EphemeralDataProtectionProvider());

    private sealed record BranchFixture(
        DbContextOptions<CredoraDbContext> Options,
        TestOrganizationContext Context,
        Guid BranchId)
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
