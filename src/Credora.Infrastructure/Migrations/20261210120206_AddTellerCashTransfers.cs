using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTellerCashTransfers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "teller_cash_transfers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FromTellerSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    ToTellerSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RequestedById = table.Column<Guid>(type: "uuid", nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResolvedById = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_teller_cash_transfers", x => x.Id);
                    table.UniqueConstraint("AK_teller_cash_transfers_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.CheckConstraint("CK_teller_cash_transfers_amount_and_sessions", "\"Amount\" > 0 AND \"FromTellerSessionId\" <> \"ToTellerSessionId\"");
                    table.CheckConstraint("CK_teller_cash_transfers_resolution", "(\"Status\" = 'Pending' AND \"ResolvedAt\" IS NULL AND \"ResolvedById\" IS NULL) OR (\"Status\" IN ('Accepted', 'Cancelled') AND \"ResolvedAt\" IS NOT NULL AND \"ResolvedById\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_teller_cash_transfers_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_teller_cash_transfers_teller_sessions_FromTellerSessionId_O~",
                        columns: x => new { x.FromTellerSessionId, x.OrganizationId },
                        principalTable: "teller_sessions",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_teller_cash_transfers_teller_sessions_ToTellerSessionId_Org~",
                        columns: x => new { x.ToTellerSessionId, x.OrganizationId },
                        principalTable: "teller_sessions",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_teller_cash_transfers_FromTellerSessionId_OrganizationId",
                table: "teller_cash_transfers",
                columns: new[] { "FromTellerSessionId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_teller_cash_transfers_OrganizationId_FromTellerSessionId_St~",
                table: "teller_cash_transfers",
                columns: new[] { "OrganizationId", "FromTellerSessionId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_teller_cash_transfers_OrganizationId_ToTellerSessionId_Stat~",
                table: "teller_cash_transfers",
                columns: new[] { "OrganizationId", "ToTellerSessionId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_teller_cash_transfers_ToTellerSessionId_OrganizationId",
                table: "teller_cash_transfers",
                columns: new[] { "ToTellerSessionId", "OrganizationId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "teller_cash_transfers");
        }
    }
}
