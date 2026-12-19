using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Application.Abstractions;
using Credora.Domain.Inventory;
using Credora.Infrastructure.Data;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Credora.Tests;

public sealed class InventoryPurchaseOrderTests
{
    [Fact]
    public async Task CreatePurchaseOrder_IsIdempotentForMatchingRequest()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = CreateDb(options, context);
        var supplier = new Supplier
        {
            OrganizationId = organizationId,
            Code = "SUP-A",
            Name = "Supplier A"
        };
        var item = new InventoryItem
        {
            OrganizationId = organizationId,
            Code = "ITEM-A",
            Name = "Item A",
            UnitCode = "EA"
        };
        db.AddRange(supplier, item);
        await db.SaveChangesAsync();

        var request = new CreateInventoryPurchaseOrderRequest(
            supplier.Id,
            Guid.NewGuid(),
            [new CreateInventoryPurchaseOrderLineRequest(item.Id, "12.5", "25.0000")],
            "Initial order");
        var controller = new InventoryPurchaseOrdersController(db, context, context);

        var first = await controller.CreatePurchaseOrder(request, CancellationToken.None);
        var second = await controller.CreatePurchaseOrder(request, CancellationToken.None);

        var firstOrder = Assert.IsType<InventoryPurchaseOrderResponse>(
            Assert.IsType<OkObjectResult>(first.Result).Value);
        var secondOrder = Assert.IsType<InventoryPurchaseOrderResponse>(
            Assert.IsType<OkObjectResult>(second.Result).Value);
        Assert.Equal(firstOrder.Id, secondOrder.Id);
        Assert.Equal(InventoryPurchaseOrderStatus.PendingApproval, firstOrder.Status);
        Assert.Equal("12.5", Assert.Single(firstOrder.Lines).OrderedQuantity);
        Assert.Equal(1, await db.InventoryPurchaseOrders.CountAsync());
    }

    [Fact]
    public async Task GetOpenLines_ExcludesPendingAndPostedReceiptQuantities()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = CreateDb(options, context);
        var supplier = new Supplier
        {
            OrganizationId = organizationId,
            Code = "SUP-A",
            Name = "Supplier A"
        };
        var item = new InventoryItem
        {
            OrganizationId = organizationId,
            Code = "ITEM-A",
            Name = "Item A",
            UnitCode = "EA"
        };
        var order = new InventoryPurchaseOrder
        {
            OrganizationId = organizationId,
            SupplierId = supplier.Id,
            Supplier = supplier,
            IdempotencyKey = Guid.NewGuid(),
            Reference = "PO-OPEN",
            RequestedById = Guid.NewGuid(),
            RequestedAt = DateTimeOffset.UtcNow,
            Lines =
            [
                new InventoryPurchaseOrderLine
                {
                    OrganizationId = organizationId,
                    InventoryItemId = item.Id,
                    Item = item,
                    Quantity = 10m
                }
            ]
        };
        order.Approve(context.UserId!.Value, DateTimeOffset.UtcNow);
        db.InventoryPurchaseOrders.Add(order);
        await db.SaveChangesAsync();
        var line = Assert.Single(order.Lines);
        var pendingReceipt = new InventoryStockMovement
        {
            OrganizationId = organizationId,
            InventoryItemId = item.Id,
            PurchaseOrderLineId = line.Id,
            Quantity = 2m,
            RequestedById = Guid.NewGuid(),
            RequestedAt = DateTimeOffset.UtcNow
        };
        var postedReceipt = new InventoryStockMovement
        {
            OrganizationId = organizationId,
            InventoryItemId = item.Id,
            PurchaseOrderLineId = line.Id,
            Quantity = 3m,
            RequestedById = Guid.NewGuid(),
            RequestedAt = DateTimeOffset.UtcNow
        };
        postedReceipt.Approve(Guid.NewGuid(), DateTimeOffset.UtcNow);
        db.InventoryStockMovements.AddRange(pendingReceipt, postedReceipt);
        await db.SaveChangesAsync();

        var action = await new InventoryPurchaseOrdersController(db, context, context)
            .GetOpenLines(new PaginationQuery(), CancellationToken.None);

        var response = Assert.IsType<PagedResponse<OpenInventoryPurchaseOrderLineResponse>>(
            Assert.IsType<OkObjectResult>(action.Result).Value);
        var openLine = Assert.Single(response.Items);
        Assert.Equal("5", openLine.RemainingQuantity);
        Assert.Equal(order.Reference, openLine.PurchaseOrderReference);
    }

    [Fact]
    public async Task PurchaseOrderReads_AreScopedToActiveOrganization()
    {
        var organizationId = Guid.NewGuid();
        var otherOrganizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = CreateDb(options, context);
        await SeedApprovedOrderAsync(db, organizationId, "OWN");

        var otherContext = new TestOrganizationContext(otherOrganizationId);
        await using (var otherDb = CreateDb(options, otherContext))
        {
            await SeedApprovedOrderAsync(otherDb, otherOrganizationId, "OTHER");
        }

        var controller = new InventoryPurchaseOrdersController(db, context, context);
        var ordersAction = await controller.GetPurchaseOrders(
            new PaginationQuery(),
            CancellationToken.None);
        var linesAction = await controller.GetOpenLines(
            new PaginationQuery(),
            CancellationToken.None);

        var orders = Assert.IsType<PagedResponse<InventoryPurchaseOrderResponse>>(
            Assert.IsType<OkObjectResult>(ordersAction.Result).Value);
        var lines = Assert.IsType<PagedResponse<OpenInventoryPurchaseOrderLineResponse>>(
            Assert.IsType<OkObjectResult>(linesAction.Result).Value);
        Assert.Equal(1, orders.TotalCount);
        Assert.Equal("PO-OWN", Assert.Single(orders.Items).Reference);
        Assert.Equal(1, lines.TotalCount);
        Assert.Equal("PO-OWN", Assert.Single(lines.Items).PurchaseOrderReference);
    }

    [Fact]
    public async Task CreatePurchaseOrder_RejectsSupplierFromAnotherOrganization()
    {
        var organizationId = Guid.NewGuid();
        var otherOrganizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = CreateDb(options, context);
        var otherContext = new TestOrganizationContext(otherOrganizationId);
        Guid supplierId;
        Guid itemId;
        await using (var otherDb = CreateDb(options, otherContext))
        {
            var supplier = new Supplier
            {
                OrganizationId = otherOrganizationId,
                Code = "SUP-OTHER",
                Name = "Other Supplier"
            };
            var item = new InventoryItem
            {
                OrganizationId = otherOrganizationId,
                Code = "ITEM-OTHER",
                Name = "Other Item",
                UnitCode = "EA"
            };
            otherDb.AddRange(supplier, item);
            await otherDb.SaveChangesAsync();
            supplierId = supplier.Id;
            itemId = item.Id;
        }

        var result = await new InventoryPurchaseOrdersController(db, context, context)
            .CreatePurchaseOrder(
                new CreateInventoryPurchaseOrderRequest(
                    supplierId,
                    Guid.NewGuid(),
                    [new CreateInventoryPurchaseOrderLineRequest(itemId, "1", "25.0000")],
                    null),
                CancellationToken.None);

        Assert.IsType<BadRequestObjectResult>(result.Result);
        Assert.Equal(0, await db.InventoryPurchaseOrders.CountAsync());
    }

    [Fact]
    public async Task CreateLinkedReceipt_RejectsQuantityAboveUnreservedOrderRemainder()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        await using var db = CreateDb(options, context);
        var supplier = new Supplier
        {
            OrganizationId = organizationId,
            Code = "SUP-A",
            Name = "Supplier A"
        };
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
        var order = new InventoryPurchaseOrder
        {
            OrganizationId = organizationId,
            SupplierId = supplier.Id,
            Supplier = supplier,
            IdempotencyKey = Guid.NewGuid(),
            Reference = "PO-LIMIT",
            RequestedById = Guid.NewGuid(),
            RequestedAt = DateTimeOffset.UtcNow,
            Lines =
            [
                new InventoryPurchaseOrderLine
                {
                    OrganizationId = organizationId,
                    InventoryItemId = item.Id,
                    Item = item,
                    Quantity = 10m
                }
            ]
        };
        order.Approve(context.UserId!.Value, DateTimeOffset.UtcNow);
        db.InventoryPurchaseOrders.Add(order);
        db.StockLocations.Add(location);
        await db.SaveChangesAsync();
        var line = Assert.Single(order.Lines);
        db.InventoryStockMovements.Add(new InventoryStockMovement
        {
            OrganizationId = organizationId,
            InventoryItemId = item.Id,
            DestinationLocationId = location.Id,
            SupplierId = supplier.Id,
            PurchaseOrderLineId = line.Id,
            Type = InventoryStockMovementType.SupplierReceipt,
            Quantity = 7m,
            IdempotencyKey = Guid.NewGuid(),
            Reference = "STK-PENDING",
            RequestedById = Guid.NewGuid(),
            RequestedAt = DateTimeOffset.UtcNow
        });
        await db.SaveChangesAsync();

        var result = await new InventoryStockController(db, context, context)
            .CreateMovement(
                new CreateInventoryStockMovementRequest(
                    item.Id,
                    InventoryStockMovementType.SupplierReceipt,
                    null,
                    location.Id,
                    supplier.Id,
                    "4",
                    Guid.NewGuid(),
                    null,
                    null,
                    line.Id),
                CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(result.Result);
        Assert.Equal(1, await db.InventoryStockMovements.CountAsync());
    }

    [Fact]
    public async Task CreateLinkedReceipt_AllowsPartialReceiptWithinApprovedOrder()
    {
        var organizationId = Guid.NewGuid();
        var context = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        await using var db = CreateDb(options, context);
        var supplier = new Supplier
        {
            OrganizationId = organizationId,
            Code = "SUP-A",
            Name = "Supplier A"
        };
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
        var order = new InventoryPurchaseOrder
        {
            OrganizationId = organizationId,
            SupplierId = supplier.Id,
            Supplier = supplier,
            IdempotencyKey = Guid.NewGuid(),
            Reference = "PO-PARTIAL",
            RequestedById = Guid.NewGuid(),
            RequestedAt = DateTimeOffset.UtcNow,
            Lines =
            [
                new InventoryPurchaseOrderLine
                {
                    OrganizationId = organizationId,
                    InventoryItemId = item.Id,
                    Item = item,
                    Quantity = 10m
                }
            ]
        };
        order.Approve(context.UserId!.Value, DateTimeOffset.UtcNow);
        db.InventoryPurchaseOrders.Add(order);
        db.StockLocations.Add(location);
        await db.SaveChangesAsync();
        var line = Assert.Single(order.Lines);

        var result = await new InventoryStockController(db, context, context)
            .CreateMovement(
                new CreateInventoryStockMovementRequest(
                    item.Id,
                    InventoryStockMovementType.SupplierReceipt,
                    null,
                    location.Id,
                    supplier.Id,
                    "4",
                    Guid.NewGuid(),
                    null,
                    null,
                    line.Id),
                CancellationToken.None);

        var response = Assert.IsType<InventoryStockMovementResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(line.Id, response.PurchaseOrderLineId);
        Assert.Equal(order.Reference, response.PurchaseOrderReference);
        Assert.Equal(1, await db.InventoryStockMovements.CountAsync());
    }

    [Fact]
    public async Task ApprovePurchaseOrder_RequiresIndependentStaffMember()
    {
        var organizationId = Guid.NewGuid();
        var requester = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Ignore(InMemoryEventId.TransactionIgnoredWarning))
            .Options;
        await using var db = CreateDb(options, requester);
        var order = await AddPendingOrderAsync(
            db,
            organizationId,
            requester.UserId!.Value,
            "PO-DUAL-CONTROL");
        var controller = new InventoryPurchaseOrdersController(db, requester, requester);

        var selfApproval = await controller.ApprovePurchaseOrder(order.Id, CancellationToken.None);
        var independentReviewer = new TestOrganizationContext(organizationId);
        var approved = await new InventoryPurchaseOrdersController(db, requester, independentReviewer)
            .ApprovePurchaseOrder(order.Id, CancellationToken.None);

        Assert.IsType<ConflictObjectResult>(selfApproval.Result);
        var response = Assert.IsType<InventoryPurchaseOrderResponse>(
            Assert.IsType<OkObjectResult>(approved.Result).Value);
        Assert.Equal(InventoryPurchaseOrderStatus.Approved, response.Status);
        Assert.Equal(independentReviewer.UserId, response.ResolvedById);
    }

    [Fact]
    public async Task RejectPurchaseOrder_RecordsIndependentDecisionAndReason()
    {
        var organizationId = Guid.NewGuid();
        var requester = new TestOrganizationContext(organizationId);
        var options = new DbContextOptionsBuilder<CredoraDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;
        await using var db = CreateDb(options, requester);
        var order = await AddPendingOrderAsync(
            db,
            organizationId,
            requester.UserId!.Value,
            "PO-REJECT");
        var reviewer = new TestOrganizationContext(organizationId);

        var result = await new InventoryPurchaseOrdersController(db, requester, reviewer)
            .RejectPurchaseOrder(
                order.Id,
                new RejectInventoryPurchaseOrderRequest("Supplier is not approved"),
                CancellationToken.None);

        var response = Assert.IsType<InventoryPurchaseOrderResponse>(
            Assert.IsType<OkObjectResult>(result.Result).Value);
        Assert.Equal(InventoryPurchaseOrderStatus.Rejected, response.Status);
        Assert.Equal("Supplier is not approved", response.RejectionReason);
        Assert.Equal(reviewer.UserId, response.ResolvedById);
    }

    [Fact]
    public void Approve_RequiresIndependentStaffMember()
    {
        var requester = Guid.NewGuid();
        var order = new InventoryPurchaseOrder { RequestedById = requester };

        var exception = Assert.Throws<InvalidOperationException>(() =>
            order.Approve(requester, DateTimeOffset.UtcNow));

        Assert.Contains("different staff member", exception.Message);
        Assert.Equal(InventoryPurchaseOrderStatus.PendingApproval, order.Status);
    }

    [Fact]
    public void Approve_RecordsIndependentDecision()
    {
        var requester = Guid.NewGuid();
        var approver = Guid.NewGuid();
        var order = new InventoryPurchaseOrder { RequestedById = requester };
        var resolvedAt = DateTimeOffset.UtcNow;

        order.Approve(approver, resolvedAt);

        Assert.Equal(InventoryPurchaseOrderStatus.Approved, order.Status);
        Assert.Equal(approver, order.ResolvedById);
        Assert.Equal(resolvedAt, order.ResolvedAt);
    }

    [Fact]
    public void Reject_RequiresAndRecordsReason()
    {
        var requester = Guid.NewGuid();
        var approver = Guid.NewGuid();
        var order = new InventoryPurchaseOrder { RequestedById = requester };
        var resolvedAt = DateTimeOffset.UtcNow;

        order.Reject(approver, resolvedAt, " Supplier terms need review ");

        Assert.Equal(InventoryPurchaseOrderStatus.Rejected, order.Status);
        Assert.Equal("Supplier terms need review", order.RejectionReason);
        Assert.Equal(approver, order.ResolvedById);
        Assert.Equal(resolvedAt, order.ResolvedAt);
    }

    private static CredoraDbContext CreateDb(
        DbContextOptions<CredoraDbContext> options,
        TestOrganizationContext context) =>
        new(
            options,
            context,
            context,
            new EphemeralDataProtectionProvider());

    private static async Task SeedApprovedOrderAsync(
        CredoraDbContext db,
        Guid organizationId,
        string prefix)
    {
        var supplier = new Supplier
        {
            OrganizationId = organizationId,
            Code = $"SUP-{prefix}",
            Name = $"{prefix} Supplier"
        };
        var item = new InventoryItem
        {
            OrganizationId = organizationId,
            Code = $"ITEM-{prefix}",
            Name = $"{prefix} Item",
            UnitCode = "EA"
        };
        var order = new InventoryPurchaseOrder
        {
            OrganizationId = organizationId,
            SupplierId = supplier.Id,
            Supplier = supplier,
            IdempotencyKey = Guid.NewGuid(),
            Reference = $"PO-{prefix}",
            RequestedById = Guid.NewGuid(),
            RequestedAt = DateTimeOffset.UtcNow,
            Lines =
            [
                new InventoryPurchaseOrderLine
                {
                    OrganizationId = organizationId,
                    InventoryItemId = item.Id,
                    Item = item,
                    Quantity = 10m
                }
            ]
        };
        order.Approve(Guid.NewGuid(), DateTimeOffset.UtcNow);
        db.InventoryPurchaseOrders.Add(order);
        await db.SaveChangesAsync();
    }

    private static async Task<InventoryPurchaseOrder> AddPendingOrderAsync(
        CredoraDbContext db,
        Guid organizationId,
        Guid requesterId,
        string reference)
    {
        var supplier = new Supplier
        {
            OrganizationId = organizationId,
            Code = $"SUP-{reference[^5..]}",
            Name = "Test Supplier"
        };
        var item = new InventoryItem
        {
            OrganizationId = organizationId,
            Code = $"ITEM-{reference[^5..]}",
            Name = "Test Item",
            UnitCode = "EA"
        };
        var order = new InventoryPurchaseOrder
        {
            OrganizationId = organizationId,
            SupplierId = supplier.Id,
            Supplier = supplier,
            IdempotencyKey = Guid.NewGuid(),
            Reference = reference,
            RequestedById = requesterId,
            RequestedAt = DateTimeOffset.UtcNow,
            Lines =
            [
                new InventoryPurchaseOrderLine
                {
                    OrganizationId = organizationId,
                    InventoryItemId = item.Id,
                    Item = item,
                    Quantity = 10m
                }
            ]
        };
        db.InventoryPurchaseOrders.Add(order);
        await db.SaveChangesAsync();
        return order;
    }

    private sealed class TestOrganizationContext(Guid organizationId) :
        IOrganizationContext,
        ICurrentActorContext
    {
        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => true;
        public Guid? UserId { get; } = Guid.NewGuid();
    }
}
