using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Application.Abstractions;
using Credora.Domain.Inventory;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Credora.Tests;

public sealed class InventoryStockControllerTests
{
    [Fact]
    public async Task GetBalances_ReturnsOnlyPostedMovementsInActiveOrganization()
    {
        var organizationId = Guid.NewGuid();
        var otherOrganizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = new CredoraDbContext(
            options,
            context,
            context,
            new EphemeralDataProtectionProvider());

        var item = new InventoryItem
        {
            OrganizationId = organizationId,
            Code = "ITEM-A",
            Name = "Item A",
            UnitCode = "EA"
        };
        var location = new StockLocation
        {
            OrganizationId = organizationId,
            Code = "LOC-A",
            Name = "Location A"
        };
        db.InventoryItems.Add(item);
        db.StockLocations.Add(location);
        db.InventoryStockMovements.AddRange(
            PostedMovement(
                organizationId,
                item.Id,
                InventoryStockMovementType.SupplierReceipt,
                10m,
                null,
                location.Id),
            PostedMovement(
                organizationId,
                item.Id,
                InventoryStockMovementType.Issue,
                3m,
                location.Id,
                null),
            PendingMovement(organizationId, item.Id, 50m, location.Id));
        await db.SaveChangesAsync();

        var otherContext = new TestOrganizationContext(otherOrganizationId);
        await using (var otherDb = new CredoraDbContext(
                         options,
                         otherContext,
                         otherContext,
                         new EphemeralDataProtectionProvider()))
        {
            var otherItem = new InventoryItem
            {
                OrganizationId = otherOrganizationId,
                Code = "ITEM-B",
                Name = "Item B",
                UnitCode = "EA"
            };
            var otherLocation = new StockLocation
            {
                OrganizationId = otherOrganizationId,
                Code = "LOC-B",
                Name = "Location B"
            };
            otherDb.InventoryItems.Add(otherItem);
            otherDb.StockLocations.Add(otherLocation);
            otherDb.InventoryStockMovements.Add(PostedMovement(
                otherOrganizationId,
                otherItem.Id,
                InventoryStockMovementType.SupplierReceipt,
                100m,
                null,
                otherLocation.Id));
            await otherDb.SaveChangesAsync();
        }

        var action = await new InventoryStockController(db, context, context).GetBalances(
            new PaginationQuery(),
            CancellationToken.None);

        var response = Assert.IsType<PagedResponse<InventoryStockBalanceResponse>>(
            Assert.IsType<OkObjectResult>(action.Result).Value);
        var balance = Assert.Single(response.Items);
        Assert.Equal(item.Id, balance.InventoryItemId);
        Assert.Equal(location.Id, balance.StockLocationId);
        Assert.Equal("ITEM-A", balance.ItemCode);
        Assert.Equal("LOC-A", balance.LocationCode);
        Assert.Equal("7", balance.Quantity);
        Assert.Equal(1, response.TotalCount);
    }

    private static InventoryStockMovement PostedMovement(
        Guid organizationId,
        Guid itemId,
        InventoryStockMovementType type,
        decimal quantity,
        Guid? sourceLocationId,
        Guid? destinationLocationId)
    {
        var movement = new InventoryStockMovement
        {
            OrganizationId = organizationId,
            InventoryItemId = itemId,
            Type = type,
            Quantity = quantity,
            SourceLocationId = sourceLocationId,
            DestinationLocationId = destinationLocationId,
            RequestedById = Guid.NewGuid(),
            RequestedAt = DateTimeOffset.UtcNow
        };
        movement.Approve(Guid.NewGuid(), DateTimeOffset.UtcNow);
        return movement;
    }

    private static InventoryStockMovement PendingMovement(
        Guid organizationId,
        Guid itemId,
        decimal quantity,
        Guid? destinationLocationId) =>
        new()
        {
            OrganizationId = organizationId,
            InventoryItemId = itemId,
            Type = InventoryStockMovementType.SupplierReceipt,
            Quantity = quantity,
            DestinationLocationId = destinationLocationId,
            RequestedById = Guid.NewGuid(),
            RequestedAt = DateTimeOffset.UtcNow
        };

    private sealed class TestOrganizationContext(Guid organizationId) :
        IOrganizationContext,
        ICurrentActorContext
    {
        private readonly Guid userId = Guid.NewGuid();

        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => true;
        public Guid? UserId => userId;
    }
}
