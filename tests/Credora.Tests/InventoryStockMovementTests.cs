using Credora.Domain.Inventory;

namespace Credora.Tests;

public sealed class InventoryStockMovementTests
{
    [Fact]
    public void Calculate_IgnoresUnpostedMovesAndAppliesTransfersAndReturns()
    {
        var itemId = Guid.NewGuid();
        var sourceId = Guid.NewGuid();
        var destinationId = Guid.NewGuid();
        var movements = new[]
        {
            NewMovement(itemId, InventoryStockMovementType.SupplierReceipt, 10m, sourceId, null),
            NewMovement(itemId, InventoryStockMovementType.Transfer, 4m, sourceId, destinationId),
            NewMovement(itemId, InventoryStockMovementType.Issue, 3m, destinationId, null),
            NewMovement(itemId, InventoryStockMovementType.SupplierReturn, 2m, sourceId, null),
            new InventoryStockMovement
            {
                InventoryItemId = itemId,
                Type = InventoryStockMovementType.CustomerReturn,
                Quantity = 99m,
                DestinationLocationId = destinationId
            }
        };

        var balances = InventoryStockBalanceCalculator.Calculate(movements);

        Assert.Equal(4m, balances[(itemId, sourceId)]);
        Assert.Equal(1m, balances[(itemId, destinationId)]);
    }

    [Fact]
    public void ValidateCanPost_PreventsNegativeStockAtSource()
    {
        var itemId = Guid.NewGuid();
        var sourceId = Guid.NewGuid();
        var movement = new InventoryStockMovement
        {
            InventoryItemId = itemId,
            Type = InventoryStockMovementType.Issue,
            Quantity = 2m,
            SourceLocationId = sourceId
        };
        var balances = new Dictionary<(Guid ItemId, Guid LocationId), decimal>
        {
            [(itemId, sourceId)] = 1.9999m
        };

        Assert.Equal(
            "The movement would make stock negative at the source location.",
            InventoryStockBalanceCalculator.ValidateCanPost(movement, balances));
    }

    [Fact]
    public void Approve_RequiresIndependentStaffAndMakesMovementTerminal()
    {
        var requester = Guid.NewGuid();
        var movement = new InventoryStockMovement
        {
            RequestedById = requester,
            RequestedAt = DateTimeOffset.UtcNow
        };

        Assert.Throws<InvalidOperationException>(() => movement.Approve(requester, DateTimeOffset.UtcNow));
        movement.Approve(Guid.NewGuid(), DateTimeOffset.UtcNow);

        Assert.Equal(InventoryStockMovementStatus.Posted, movement.Status);
        Assert.NotNull(movement.PostedAt);
        Assert.Equal(1, movement.Revision);
        Assert.Throws<InvalidOperationException>(() => movement.Approve(Guid.NewGuid(), DateTimeOffset.UtcNow));
    }

    private static InventoryStockMovement NewMovement(
        Guid itemId,
        InventoryStockMovementType type,
        decimal quantity,
        Guid locationId,
        Guid? destinationLocationId)
    {
        var movement = new InventoryStockMovement
        {
            InventoryItemId = itemId,
            Type = type,
            Quantity = quantity,
            SourceLocationId = type is InventoryStockMovementType.Issue or InventoryStockMovementType.SupplierReturn
                ? locationId
                : type == InventoryStockMovementType.Transfer ? locationId : null,
            DestinationLocationId = type is InventoryStockMovementType.SupplierReceipt or InventoryStockMovementType.CustomerReturn
                ? locationId
                : type == InventoryStockMovementType.Transfer ? destinationLocationId : null,
            SupplierId = type is InventoryStockMovementType.SupplierReceipt or InventoryStockMovementType.SupplierReturn
                ? Guid.NewGuid()
                : null,
            RequestedById = Guid.NewGuid(),
            RequestedAt = DateTimeOffset.UtcNow
        };
        movement.Approve(Guid.NewGuid(), DateTimeOffset.UtcNow);
        return movement;
    }
}
