using Credora.Api.Contracts;
using Credora.Api.Controllers;
using Credora.Api.Authorization;
using Credora.Api.Email;
using Credora.Api.Notifications;
using Credora.Application.Abstractions;
using Credora.Domain.Inventory;
using Credora.Domain.Notifications;
using Credora.Domain.Organizations;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Identity;
using Credora.Infrastructure.Organization;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Npgsql;

namespace Credora.Tests;

public sealed class PostgreSqlFactAttribute : FactAttribute
{
    public PostgreSqlFactAttribute()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("CREDORA_TEST_CONNECTION")))
            Skip = "Set CREDORA_TEST_CONNECTION to run isolated PostgreSQL workflow tests.";
    }
}

public sealed class PostgreSqlWorkflowIntegrationTests
{
    [PostgreSqlFact]
    public async Task InventoryAndNotificationWorkflowsPersistInAnIsolatedSchema()
    {
        var connectionString = Environment.GetEnvironmentVariable("CREDORA_TEST_CONNECTION")!;
        var baseConnection = new NpgsqlConnectionStringBuilder(connectionString);
        var databaseName = baseConnection.Database;
        if (string.IsNullOrWhiteSpace(databaseName))
            throw new InvalidOperationException("CREDORA_TEST_CONNECTION must name a test database.");
        if (!databaseName.Contains("test", StringComparison.OrdinalIgnoreCase) &&
            Environment.GetEnvironmentVariable("CREDORA_TEST_ALLOW_SHARED_DATABASE_SCHEMA") != "1")
        {
            throw new InvalidOperationException(
                "Use a dedicated test database or explicitly enable an isolated schema in a shared development database.");
        }

        var schema = $"credora_it_{Guid.NewGuid():N}";
        await using var adminConnection = new NpgsqlConnection(baseConnection.ConnectionString);
        await adminConnection.OpenAsync();
        await using (var createSchema = new NpgsqlCommand($"CREATE SCHEMA \"{schema}\"", adminConnection))
            await createSchema.ExecuteNonQueryAsync();

        try
        {
            baseConnection.SearchPath = schema;
            var options = new DbContextOptionsBuilder<CredoraDbContext>()
                .UseNpgsql(baseConnection.ConnectionString)
                .Options;

            var organizationId = Guid.NewGuid();
            var otherOrganizationId = Guid.NewGuid();
            var requester = new TestOrganizationActor(organizationId);
            await using var db = CreateDb(options, requester);
            await db.Database.MigrateAsync("20261217070558_ConsolidatedCredoraBaseline");

            var permissionsAddedByMigration = new Dictionary<string, string[]>
            {
                ["BRANCH_MANAGER"] = [PermissionCodes.TellerSessionsTransfer],
                ["TELLER_CASHIER"] = [PermissionCodes.PaymentsRead, PermissionCodes.PaymentsRecord],
                ["LOAN_OFFICER"] =
                [
                    PermissionCodes.LoanApplicationRecordRepaymentSchedule,
                    PermissionCodes.LoanApplicationRecordRestructuringRequest
                ],
                ["READ_ONLY_AUDITOR"] = [PermissionCodes.ReportExport]
            };
            var existingDefaultRoles = DefaultOrganizationRoleCatalog.CreateForOrganization(organizationId);
            foreach (var role in existingDefaultRoles)
            {
                if (!permissionsAddedByMigration.TryGetValue(role.Code, out var permissionsToRemove))
                    continue;

                foreach (var permission in permissionsToRemove)
                    role.Permissions.Remove(role.Permissions.Single(x => x.PermissionCode == permission));
            }

            db.Organizations.Add(CreateOrganization(organizationId));
            db.OrganizationRoles.AddRange(existingDefaultRoles);
            db.OrganizationRoles.Add(new OrganizationRole
            {
                OrganizationId = organizationId,
                Code = "OWNER",
                Name = "Organization Owner",
                Permissions =
                [
                    new OrganizationRolePermission
                    {
                        OrganizationId = organizationId,
                        PermissionCode = PermissionCodes.AuditRead
                    }
                ]
            });
            db.OrganizationRoles.Add(new OrganizationRole
            {
                OrganizationId = organizationId,
                Code = "CUSTOM",
                Name = "Custom role",
                Permissions =
                [
                    new OrganizationRolePermission
                    {
                        OrganizationId = organizationId,
                        PermissionCode = PermissionCodes.CustomerRead
                    }
                ]
            });
            await db.SaveChangesAsync();

            await db.Database.MigrateAsync();
            db.ChangeTracker.Clear();

            var migratedRoles = await db.OrganizationRoles
                .Include(role => role.Permissions)
                .ToDictionaryAsync(role => role.Code);
            foreach (var (roleCode, permissions) in permissionsAddedByMigration)
            {
                var rolePermissions = migratedRoles[roleCode].Permissions
                    .Select(permission => permission.PermissionCode)
                    .ToHashSet(StringComparer.Ordinal);
                Assert.All(permissions, permission => Assert.Contains(permission, rolePermissions));
            }
            Assert.Contains(
                PermissionCodes.BranchRead,
                migratedRoles["BRANCH_MANAGER"].Permissions.Select(permission => permission.PermissionCode));
            Assert.Equal(
                [PermissionCodes.AuditRead],
                migratedRoles["OWNER"].Permissions.Select(permission => permission.PermissionCode).ToArray());
            Assert.Equal(
                [PermissionCodes.CustomerRead],
                migratedRoles["CUSTOM"].Permissions.Select(permission => permission.PermissionCode).ToArray());

            var supplier = new Supplier
            {
                OrganizationId = organizationId,
                Code = Code("SUP"),
                Name = "Integration supplier"
            };
            var item = new InventoryItem
            {
                OrganizationId = organizationId,
                Code = Code("ITEM"),
                Name = "Integration item",
                UnitCode = "EA"
            };
            var location = new StockLocation
            {
                OrganizationId = organizationId,
                Code = Code("LOC"),
                Name = "Integration location"
            };
            var otherSupplier = new Supplier
            {
                OrganizationId = otherOrganizationId,
                Code = Code("SUP"),
                Name = "Other organization supplier"
            };
            var otherItem = new InventoryItem
            {
                OrganizationId = otherOrganizationId,
                Code = Code("ITEM"),
                Name = "Other organization item",
                UnitCode = "EA"
            };

            db.AddRange(supplier, item, location);
            await db.SaveChangesAsync();

            var otherActor = new TestOrganizationActor(otherOrganizationId);
            await using (var otherDb = CreateDb(options, otherActor))
            {
                otherDb.Organizations.Add(CreateOrganization(otherOrganizationId));
                otherDb.AddRange(otherSupplier, otherItem);
                await otherDb.SaveChangesAsync();
            }

            var purchaseOrders = new InventoryPurchaseOrdersController(db, requester, requester);
            var createOrder = await purchaseOrders.CreatePurchaseOrder(
                new CreateInventoryPurchaseOrderRequest(
                    supplier.Id,
                    Guid.NewGuid(),
                    [new CreateInventoryPurchaseOrderLineRequest(item.Id, "10", "25.0000")],
                    null),
                CancellationToken.None);
            var pendingOrder = Assert.IsType<InventoryPurchaseOrderResponse>(
                Assert.IsType<OkObjectResult>(createOrder.Result).Value);
            Assert.Equal(InventoryPurchaseOrderStatus.PendingApproval, pendingOrder.Status);

            var reviewer = new TestOrganizationActor(organizationId);
            var approval = await new InventoryPurchaseOrdersController(db, requester, reviewer)
                .ApprovePurchaseOrder(pendingOrder.Id, CancellationToken.None);
            var approvedOrder = Assert.IsType<InventoryPurchaseOrderResponse>(
                Assert.IsType<OkObjectResult>(approval.Result).Value);
            Assert.Equal(InventoryPurchaseOrderStatus.Approved, approvedOrder.Status);

            var lineId = Assert.Single(approvedOrder.Lines).Id;
            var movementController = new InventoryStockController(db, requester, requester);
            var receiptResult = await movementController.CreateMovement(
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
                    lineId),
                CancellationToken.None);
            var receipt = Assert.IsType<InventoryStockMovementResponse>(
                Assert.IsType<OkObjectResult>(receiptResult.Result).Value);
            Assert.Equal(InventoryStockMovementStatus.PendingApproval, receipt.Status);

            var openLinesResult = await new InventoryPurchaseOrdersController(db, requester, requester)
                .GetOpenLines(new PaginationQuery(), CancellationToken.None);
            var openLines = Assert.IsType<PagedResponse<OpenInventoryPurchaseOrderLineResponse>>(
                Assert.IsType<OkObjectResult>(openLinesResult.Result).Value);
            Assert.Equal("6", Assert.Single(openLines.Items).RemainingQuantity);

            var receiptApproval = await new InventoryStockController(db, requester, reviewer)
                .ApproveMovement(receipt.Id, CancellationToken.None);
            var postedReceipt = Assert.IsType<InventoryStockMovementResponse>(
                Assert.IsType<OkObjectResult>(receiptApproval.Result).Value);
            Assert.Equal(InventoryStockMovementStatus.Posted, postedReceipt.Status);

            var overReceipt = await new InventoryStockController(db, requester, reviewer).CreateMovement(
                new CreateInventoryStockMovementRequest(
                    item.Id,
                    InventoryStockMovementType.SupplierReceipt,
                    null,
                    location.Id,
                    supplier.Id,
                    "7",
                    Guid.NewGuid(),
                    null,
                    null,
                    lineId),
                CancellationToken.None);
            Assert.IsType<ConflictObjectResult>(overReceipt.Result);
            Assert.Equal(1, await db.InventoryStockMovements.CountAsync());

            var balancesResult = await new InventoryStockController(db, requester, requester)
                .GetBalances(new PaginationQuery(), CancellationToken.None);
            var balances = Assert.IsType<PagedResponse<InventoryStockBalanceResponse>>(
                Assert.IsType<OkObjectResult>(balancesResult.Result).Value);
            Assert.Equal("4", Assert.Single(balances.Items).Quantity);

            await using (var otherDb = CreateDb(options, otherActor))
            {
                var otherOrderResult = await new InventoryPurchaseOrdersController(
                        otherDb,
                        otherActor,
                        otherActor)
                    .CreatePurchaseOrder(
                        new CreateInventoryPurchaseOrderRequest(
                            otherSupplier.Id,
                            Guid.NewGuid(),
                            [new CreateInventoryPurchaseOrderLineRequest(otherItem.Id, "2", "25.0000")],
                            null),
                        CancellationToken.None);
                Assert.IsType<OkObjectResult>(otherOrderResult.Result);
            }

            var scopedOrdersResult = await new InventoryPurchaseOrdersController(db, requester, requester)
                .GetPurchaseOrders(new PaginationQuery(), CancellationToken.None);
            var scopedOrders = Assert.IsType<PagedResponse<InventoryPurchaseOrderResponse>>(
                Assert.IsType<OkObjectResult>(scopedOrdersResult.Result).Value);
            Assert.Equal(1, scopedOrders.TotalCount);
            Assert.Equal(pendingOrder.Id, Assert.Single(scopedOrders.Items).Id);

            var notification = new NotificationMessage
            {
                OrganizationId = organizationId,
                Channel = NotificationChannel.Email,
                Recipient = "integration@example.test",
                Subject = "Integration notification",
                Body = "Database-backed delivery test.",
                IdempotencyKey = Guid.NewGuid()
            };
            db.NotificationMessages.Add(notification);
            await db.SaveChangesAsync();

            var requestOrganization = new RequestOrganizationContext();
            requestOrganization.SetOrganization(organizationId);
            var emailDelivery = new TestEmailDelivery();
            var dispatcher = new NotificationDispatchService(
                db,
                requestOrganization,
                emailDelivery,
                TimeProvider.System,
                NullLogger<NotificationDispatchService>.Instance);
            Assert.True(await dispatcher.ProcessNextAsync(CancellationToken.None));

            db.ChangeTracker.Clear();
            var deliveredNotification = await db.NotificationMessages
                .SingleAsync(x => x.Id == notification.Id);
            var attempt = await db.NotificationDeliveryAttempts
                .SingleAsync(x => x.NotificationMessageId == notification.Id);
            Assert.Equal(NotificationDeliveryStatus.Sent, deliveredNotification.Status);
            Assert.Equal(1, deliveredNotification.AttemptCount);
            Assert.Equal(NotificationAttemptOutcome.Delivered, attempt.Outcome);
            Assert.Equal("integration-provider-reference", attempt.ProviderReference);
            Assert.Equal(1, emailDelivery.SendCount);
        }
        finally
        {
            await using var dropSchema = new NpgsqlCommand(
                $"DROP SCHEMA IF EXISTS \"{schema}\" CASCADE",
                adminConnection);
            await dropSchema.ExecuteNonQueryAsync();
        }
    }

    private static CredoraDbContext CreateDb(
        DbContextOptions<CredoraDbContext> options,
        TestOrganizationActor organization) =>
        new(options, organization, organization, new EphemeralDataProtectionProvider());

    private static Organization CreateOrganization(Guid id) =>
        new()
        {
            Id = id,
            Code = $"ORG-{id:N}"[..12],
            Name = "Integration organization",
            CurrencyCode = "USD",
            Status = OrganizationStatus.Active
        };

    private static string Code(string prefix) => $"{prefix}-{Guid.NewGuid():N}"[..13];

    private sealed class TestOrganizationActor(Guid organizationId) :
        IOrganizationContext,
        ICurrentActorContext
    {
        public Guid? OrganizationId => organizationId;
        public bool HasOrganization => true;
        public Guid? UserId { get; } = Guid.NewGuid();
    }

    private sealed class TestEmailDelivery : IEmailDelivery
    {
        public bool IsConfigured => true;
        public int SendCount { get; private set; }

        public Task SendOrganizationInvitationAsync(
            string recipient,
            string displayName,
            string organizationName,
            string roleName,
            Uri invitationUri,
            DateTimeOffset expiresAt,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task SendLoginCodeAsync(
            string recipient,
            string code,
            DateTimeOffset expiresAt,
            CancellationToken cancellationToken) =>
            throw new NotSupportedException();

        public Task<string?> SendNotificationAsync(
            string recipient,
            string subject,
            string body,
            CancellationToken cancellationToken)
        {
            SendCount++;
            return Task.FromResult<string?>("integration-provider-reference");
        }
    }
}
