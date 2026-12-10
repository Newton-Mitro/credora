using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Application.Abstractions;
using Credora.Domain.Accounting;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class AccountingPeriodsTests
{
    [Fact]
    public async Task CreateRejectsOverlappingPeriodsInActiveOrganization()
    {
        var fixture = CreateFixture();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var controller = new AccountingPeriodsController(db, fixture.Context, fixture.Context);
        Assert.IsType<OkObjectResult>((await controller.Create(
            CreateRequest("FY26-P01", new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31)),
            CancellationToken.None)).Result);

        var overlap = await controller.Create(
            CreateRequest("FY26-P02", new DateOnly(2026, 1, 31), new DateOnly(2026, 2, 28)),
            CancellationToken.None);

        Assert.Equal(
            "Accounting periods in an organization cannot overlap.",
            Assert.IsType<ConflictObjectResult>(overlap.Result).Value);
    }

    [Fact]
    public async Task CreateAllowsSameDatesInDifferentOrganizations()
    {
        var fixture = CreateFixture();
        var otherContext = new TestOrganizationContext(Guid.NewGuid(), Guid.NewGuid());
        await using (var otherDb = CreateDbContext(fixture.Options, otherContext))
        {
            var otherResult = await new AccountingPeriodsController(otherDb, otherContext, otherContext).Create(
                CreateRequest("FY26", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31)),
                CancellationToken.None);
            Assert.IsType<OkObjectResult>(otherResult.Result);
        }

        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var result = await new AccountingPeriodsController(db, fixture.Context, fixture.Context).Create(
            CreateRequest("FY26", new DateOnly(2026, 1, 1), new DateOnly(2026, 12, 31)),
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.Single(await db.AccountingPeriods.ToListAsync());
    }

    [Fact]
    public async Task CloseRequiresAnotherStaffMemberAndNoDraftVouchers()
    {
        var creatorId = Guid.NewGuid();
        var fixture = CreateFixture(creatorId);
        Guid periodId;
        await using (var creatorDb = CreateDbContext(fixture.Options, fixture.Context))
        {
            var createResult = await new AccountingPeriodsController(
                creatorDb,
                fixture.Context,
                fixture.Context).Create(
                CreateRequest("FY26-P01", new DateOnly(2026, 1, 1), new DateOnly(2026, 1, 31)),
                CancellationToken.None);
            periodId = Assert.IsType<AccountingPeriodResponse>(
                Assert.IsType<OkObjectResult>(createResult.Result).Value).Id;
            creatorDb.JournalVouchers.Add(new JournalVoucher
            {
                OrganizationId = fixture.Context.OrganizationId!.Value,
                TransactionDate = new DateOnly(2026, 1, 15),
                Description = "Pending draft",
                CurrencyCode = "BDT"
            });
            await creatorDb.SaveChangesAsync();

            var creatorClose = await new AccountingPeriodsController(
                creatorDb,
                fixture.Context,
                fixture.Context).Close(periodId, CancellationToken.None);
            Assert.Equal(
                "The staff member who created the period cannot close it.",
                Assert.IsType<ConflictObjectResult>(creatorClose).Value);
        }

        var reviewerContext = new TestOrganizationContext(fixture.Context.OrganizationId!.Value, Guid.NewGuid());
        await using (var reviewerDb = CreateDbContext(fixture.Options, reviewerContext))
        {
            var reviewerController = new AccountingPeriodsController(reviewerDb, reviewerContext, reviewerContext);
            var pendingDraftConflict = await reviewerController.Close(periodId, CancellationToken.None);
            Assert.Equal(
                "Discard or move all draft vouchers in this period before closing it.",
                Assert.IsType<ConflictObjectResult>(pendingDraftConflict).Value);

            reviewerDb.JournalVouchers.RemoveRange(await reviewerDb.JournalVouchers.ToListAsync());
            await reviewerDb.SaveChangesAsync();
            Assert.IsType<NoContentResult>(await reviewerController.Close(periodId, CancellationToken.None));
        }

        await using var verifyDb = CreateDbContext(fixture.Options, reviewerContext);
        var closedPeriod = await verifyDb.AccountingPeriods.SingleAsync(x => x.Id == periodId);
        Assert.True(closedPeriod.IsClosed);
        Assert.NotNull(closedPeriod.ClosedAt);
        Assert.Equal(reviewerContext.UserId, closedPeriod.ClosedById);
    }

    [Fact]
    public async Task CreateRejectsInvalidPeriodRange()
    {
        var fixture = CreateFixture();
        await using var db = CreateDbContext(fixture.Options, fixture.Context);
        var result = await new AccountingPeriodsController(db, fixture.Context, fixture.Context).Create(
            CreateRequest("FY26", new DateOnly(2026, 2, 1), new DateOnly(2026, 1, 1)),
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Empty(await db.AccountingPeriods.ToListAsync());
    }

    private static CreateAccountingPeriodRequest CreateRequest(
        string code,
        DateOnly startDate,
        DateOnly endDate) =>
        new(code, code, startDate, endDate);

    private static PeriodFixture CreateFixture(Guid? userId = null)
    {
        var context = new TestOrganizationContext(Guid.NewGuid(), userId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        return new PeriodFixture(options, context);
    }

    private static CredoraDbContext CreateDbContext(
        DbContextOptions<CredoraDbContext> options,
        TestOrganizationContext context) =>
        new(options, context, context, new EphemeralDataProtectionProvider());

    private sealed record PeriodFixture(
        DbContextOptions<CredoraDbContext> Options,
        TestOrganizationContext Context);

    private sealed class TestOrganizationContext(Guid organizationId, Guid? userId) :
        IOrganizationContext,
        ICurrentActorContext
    {
        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => true;
        public Guid? UserId => userId;
    }
}
