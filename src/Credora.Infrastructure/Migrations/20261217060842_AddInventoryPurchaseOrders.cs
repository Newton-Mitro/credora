using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddInventoryPurchaseOrders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "PurchaseOrderLineId",
                table: "inventory_stock_movements",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "inventory_purchase_orders",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    SupplierId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Reference = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RequestedById = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResolvedById = table.Column<Guid>(type: "uuid", nullable: true),
                    RejectionReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventory_purchase_orders", x => x.Id);
                    table.UniqueConstraint("AK_inventory_purchase_orders_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_inventory_purchase_orders_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_purchase_orders_suppliers_SupplierId_Organization~",
                        columns: x => new { x.SupplierId, x.OrganizationId },
                        principalTable: "suppliers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "inventory_purchase_order_lines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PurchaseOrderId = table.Column<Guid>(type: "uuid", nullable: false),
                    InventoryItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventory_purchase_order_lines", x => x.Id);
                    table.UniqueConstraint("AK_inventory_purchase_order_lines_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.CheckConstraint("CK_inventory_purchase_order_lines_quantity", "\"Quantity\" > 0");
                    table.ForeignKey(
                        name: "FK_inventory_purchase_order_lines_inventory_items_InventoryIte~",
                        columns: x => new { x.InventoryItemId, x.OrganizationId },
                        principalTable: "inventory_items",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_purchase_order_lines_inventory_purchase_orders_Pu~",
                        columns: x => new { x.PurchaseOrderId, x.OrganizationId },
                        principalTable: "inventory_purchase_orders",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_purchase_order_lines_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_stock_movements_PurchaseOrderLineId_OrganizationId",
                table: "inventory_stock_movements",
                columns: new[] { "PurchaseOrderLineId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_purchase_order_lines_InventoryItemId_Organization~",
                table: "inventory_purchase_order_lines",
                columns: new[] { "InventoryItemId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_purchase_order_lines_OrganizationId_PurchaseOrder~",
                table: "inventory_purchase_order_lines",
                columns: new[] { "OrganizationId", "PurchaseOrderId", "InventoryItemId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inventory_purchase_order_lines_PurchaseOrderId_Organization~",
                table: "inventory_purchase_order_lines",
                columns: new[] { "PurchaseOrderId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_purchase_orders_OrganizationId_IdempotencyKey",
                table: "inventory_purchase_orders",
                columns: new[] { "OrganizationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inventory_purchase_orders_OrganizationId_Reference",
                table: "inventory_purchase_orders",
                columns: new[] { "OrganizationId", "Reference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inventory_purchase_orders_OrganizationId_Status_RequestedAt",
                table: "inventory_purchase_orders",
                columns: new[] { "OrganizationId", "Status", "RequestedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_purchase_orders_SupplierId_OrganizationId",
                table: "inventory_purchase_orders",
                columns: new[] { "SupplierId", "OrganizationId" });

            migrationBuilder.AddForeignKey(
                name: "FK_inventory_stock_movements_inventory_purchase_order_lines_Pu~",
                table: "inventory_stock_movements",
                columns: new[] { "PurchaseOrderLineId", "OrganizationId" },
                principalTable: "inventory_purchase_order_lines",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_inventory_stock_movements_inventory_purchase_order_lines_Pu~",
                table: "inventory_stock_movements");

            migrationBuilder.DropTable(
                name: "inventory_purchase_order_lines");

            migrationBuilder.DropTable(
                name: "inventory_purchase_orders");

            migrationBuilder.DropIndex(
                name: "IX_inventory_stock_movements_PurchaseOrderLineId_OrganizationId",
                table: "inventory_stock_movements");

            migrationBuilder.DropColumn(
                name: "PurchaseOrderLineId",
                table: "inventory_stock_movements");
        }
    }
}
