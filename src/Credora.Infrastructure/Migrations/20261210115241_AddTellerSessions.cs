using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddTellerSessions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "teller_sessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchBusinessDayId = table.Column<Guid>(type: "uuid", nullable: false),
                    TellerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpenedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    OpeningCash = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    ClosedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ClosedById = table.Column<Guid>(type: "uuid", nullable: true),
                    IsClosed = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_teller_sessions", x => x.Id);
                    table.UniqueConstraint("AK_teller_sessions_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_teller_sessions_branch_business_days_BranchBusinessDayId_Or~",
                        columns: x => new { x.BranchBusinessDayId, x.OrganizationId },
                        principalTable: "branch_business_days",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_teller_sessions_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_teller_sessions_BranchBusinessDayId_OrganizationId",
                table: "teller_sessions",
                columns: new[] { "BranchBusinessDayId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_teller_sessions_OrganizationId_BranchBusinessDayId_TellerUs~",
                table: "teller_sessions",
                columns: new[] { "OrganizationId", "BranchBusinessDayId", "TellerUserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_teller_sessions_OrganizationId_TellerUserId",
                table: "teller_sessions",
                columns: new[] { "OrganizationId", "TellerUserId" },
                unique: true,
                filter: "\"IsClosed\" = FALSE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "teller_sessions");
        }
    }
}
