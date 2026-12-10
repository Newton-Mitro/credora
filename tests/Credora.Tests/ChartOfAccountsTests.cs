using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Application.Abstractions;
using Credora.Domain.Accounting;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class ChartOfAccountsTests
{
    [Fact]
    public async Task CreateRejectsDuplicateCodeWithinOrganization()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = CreateOptions();
        await using var db = CreateDbContext(options, context);
        var controller = new ChartOfAccountsController(db, context);

        Assert.IsType<OkObjectResult>((await controller.Create(
            CreateRequest("100", "Cash"),
            CancellationToken.None)).Result);
        var duplicate = await controller.Create(CreateRequest(" 100 ", "Cash account"), CancellationToken.None);

        Assert.Equal(
            "An account with this code already exists in the organization.",
            Assert.IsType<ConflictObjectResult>(duplicate.Result).Value);
    }

    [Fact]
    public async Task CreateAllowsSameCodeInDifferentOrganizations()
    {
        var options = CreateOptions();
        var otherOrganizationId = Guid.NewGuid();
        var otherContext = new TestOrganizationContext(otherOrganizationId);
        await using (var otherDb = CreateDbContext(options, otherContext))
        {
            Assert.IsType<OkObjectResult>((await new ChartOfAccountsController(otherDb, otherContext).Create(
                CreateRequest("100", "Cash"),
                CancellationToken.None)).Result);
        }

        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        await using var db = CreateDbContext(options, context);
        var result = await new ChartOfAccountsController(db, context).Create(
            CreateRequest("100", "Cash"),
            CancellationToken.None);

        Assert.IsType<OkObjectResult>(result.Result);
        Assert.Equal(organizationId, Assert.Single(await db.ChartOfAccounts.ToListAsync()).OrganizationId);
    }

    [Fact]
    public async Task CreateRejectsParentFromAnotherOrganization()
    {
        var options = CreateOptions();
        var otherOrganizationId = Guid.NewGuid();
        var otherContext = new TestOrganizationContext(otherOrganizationId);
        Guid parentId;
        await using (var otherDb = CreateDbContext(options, otherContext))
        {
            var parent = await new ChartOfAccountsController(otherDb, otherContext).Create(
                CreateRequest("100", "Assets"),
                CancellationToken.None);
            parentId = Assert.IsType<ChartOfAccountResponse>(
                Assert.IsType<OkObjectResult>(parent.Result).Value).Id;
        }

        var context = new TestOrganizationContext(Guid.NewGuid());
        await using var db = CreateDbContext(options, context);
        var result = await new ChartOfAccountsController(db, context).Create(
            CreateRequest("110", "Cash", parentId),
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result.Result);
    }

    [Fact]
    public async Task UpdateRejectsCircularParentRelationship()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = CreateOptions();
        await using var db = CreateDbContext(options, context);
        var controller = new ChartOfAccountsController(db, context);
        var parentResult = await controller.Create(CreateRequest("100", "Assets"), CancellationToken.None);
        var parentId = Assert.IsType<ChartOfAccountResponse>(
            Assert.IsType<OkObjectResult>(parentResult.Result).Value).Id;
        var childResult = await controller.Create(CreateRequest("110", "Cash", parentId), CancellationToken.None);
        var childId = Assert.IsType<ChartOfAccountResponse>(
            Assert.IsType<OkObjectResult>(childResult.Result).Value).Id;

        var update = await controller.Update(
            parentId,
            new UpdateChartOfAccountRequest(
                "Assets",
                ChartAccountType.Asset,
                NormalBalance.Debit,
                childId,
                false,
                true),
            CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(update.Result);
    }

    [Fact]
    public void AccountCodeIsUniquePerOrganizationAndParentRelationshipIsOrganizationScoped()
    {
        var context = new TestOrganizationContext(Guid.NewGuid());
        using var db = CreateDbContext(CreateOptions(), context);
        var entity = db.Model.FindEntityType(typeof(ChartOfAccount))!;
        var codeIndex = Assert.Single(
            entity.GetIndexes(),
            index => index.Properties.Select(property => property.Name)
                .SequenceEqual([nameof(ChartOfAccount.OrganizationId), nameof(ChartOfAccount.Code)]));
        var parentForeignKey = Assert.Single(
            entity.GetForeignKeys(),
            foreignKey => foreignKey.Properties.Contains(entity.FindProperty(nameof(ChartOfAccount.ParentAccountId))!));

        Assert.True(codeIndex.IsUnique);
        Assert.Equal(
            [nameof(ChartOfAccount.ParentAccountId), nameof(ChartOfAccount.OrganizationId)],
            parentForeignKey.Properties.Select(property => property.Name));
        Assert.Equal(
            [nameof(ChartOfAccount.Id), nameof(ChartOfAccount.OrganizationId)],
            parentForeignKey.PrincipalKey.Properties.Select(property => property.Name));
    }

    private static CreateChartOfAccountRequest CreateRequest(
        string code,
        string name,
        Guid? parentAccountId = null) =>
        new(
            code,
            name,
            ChartAccountType.Asset,
            NormalBalance.Debit,
            parentAccountId,
            false);

    private static DbContextOptions<CredoraDbContext> CreateOptions() =>
        new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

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
