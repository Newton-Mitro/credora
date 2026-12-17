using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddInventoryStockMovement : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "inventory_stock_movements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InventoryItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceLocationId = table.Column<Guid>(type: "uuid", nullable: true),
                    DestinationLocationId = table.Column<Guid>(type: "uuid", nullable: true),
                    SupplierId = table.Column<Guid>(type: "uuid", nullable: true),
                    Type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Reference = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ExternalReference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RequestedById = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResolvedById = table.Column<Guid>(type: "uuid", nullable: true),
                    RejectionReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    PostedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventory_stock_movements", x => x.Id);
                    table.CheckConstraint("CK_inventory_stock_movements_locations", "(\"Type\" IN ('SupplierReceipt', 'AdjustmentIncrease', 'CustomerReturn') AND \"SourceLocationId\" IS NULL AND \"DestinationLocationId\" IS NOT NULL) OR (\"Type\" IN ('Issue', 'AdjustmentDecrease', 'SupplierReturn') AND \"SourceLocationId\" IS NOT NULL AND \"DestinationLocationId\" IS NULL) OR (\"Type\" = 'Transfer' AND \"SourceLocationId\" IS NOT NULL AND \"DestinationLocationId\" IS NOT NULL AND \"SourceLocationId\" <> \"DestinationLocationId\")");
                    table.CheckConstraint("CK_inventory_stock_movements_quantity", "\"Quantity\" > 0");
                    table.ForeignKey(
                        name: "FK_inventory_stock_movements_inventory_items_InventoryItemId_O~",
                        columns: x => new { x.InventoryItemId, x.OrganizationId },
                        principalTable: "inventory_items",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_stock_movements_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_stock_movements_stock_locations_DestinationLocati~",
                        columns: x => new { x.DestinationLocationId, x.OrganizationId },
                        principalTable: "stock_locations",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_stock_movements_stock_locations_SourceLocationId_~",
                        columns: x => new { x.SourceLocationId, x.OrganizationId },
                        principalTable: "stock_locations",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_stock_movements_suppliers_SupplierId_Organization~",
                        columns: x => new { x.SupplierId, x.OrganizationId },
                        principalTable: "suppliers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_stock_movements_DestinationLocationId_Organizatio~",
                table: "inventory_stock_movements",
                columns: new[] { "DestinationLocationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_stock_movements_InventoryItemId_OrganizationId",
                table: "inventory_stock_movements",
                columns: new[] { "InventoryItemId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_stock_movements_OrganizationId_IdempotencyKey",
                table: "inventory_stock_movements",
                columns: new[] { "OrganizationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inventory_stock_movements_OrganizationId_InventoryItemId_St~",
                table: "inventory_stock_movements",
                columns: new[] { "OrganizationId", "InventoryItemId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_stock_movements_OrganizationId_Reference",
                table: "inventory_stock_movements",
                columns: new[] { "OrganizationId", "Reference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inventory_stock_movements_OrganizationId_Status_RequestedAt",
                table: "inventory_stock_movements",
                columns: new[] { "OrganizationId", "Status", "RequestedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_stock_movements_SourceLocationId_OrganizationId",
                table: "inventory_stock_movements",
                columns: new[] { "SourceLocationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_stock_movements_SupplierId_OrganizationId",
                table: "inventory_stock_movements",
                columns: new[] { "SupplierId", "OrganizationId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "inventory_stock_movements");
        }
    }
}
