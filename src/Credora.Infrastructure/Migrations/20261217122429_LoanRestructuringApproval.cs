using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LoanRestructuringApproval : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO "organization_role_permissions" ("OrganizationId", "RoleId", "PermissionCode")
                SELECT role."OrganizationId", role."Id", grants."PermissionCode"
                FROM "organization_roles" AS role
                INNER JOIN (
                    VALUES
                        ('BRANCH_MANAGER', 'loan-applications.approve-restructuring'),
                        ('FINANCE_MANAGER', 'loan-applications.approve-restructuring')
                ) AS grants("RoleCode", "PermissionCode")
                    ON role."Code" = grants."RoleCode"
                ON CONFLICT ("OrganizationId", "RoleId", "PermissionCode") DO NOTHING;
                """);

            migrationBuilder.AddColumn<string>(
                name: "ApprovalNotes",
                table: "loan_application_restructuring_requests",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ApprovedAt",
                table: "loan_application_restructuring_requests",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ApprovedByUserId",
                table: "loan_application_restructuring_requests",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<DateOnly>(
                name: "EffectiveDate",
                table: "loan_application_restructuring_requests",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "ReplacementPrincipalAmount",
                table: "loan_application_restructuring_requests",
                type: "numeric(18,4)",
                precision: 18,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "ReplacementTermMonths",
                table: "loan_application_restructuring_requests",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Status",
                table: "loan_application_restructuring_requests",
                type: "character varying(30)",
                maxLength: 30,
                nullable: false,
                defaultValue: "Pending");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DELETE FROM "organization_role_permissions" AS role_permission
                USING "organization_roles" AS role
                WHERE role_permission."OrganizationId" = role."OrganizationId"
                    AND role_permission."RoleId" = role."Id"
                    AND role_permission."PermissionCode" = 'loan-applications.approve-restructuring';
                """);
            migrationBuilder.DropColumn(
                name: "ApprovalNotes",
                table: "loan_application_restructuring_requests");

            migrationBuilder.DropColumn(
                name: "ApprovedAt",
                table: "loan_application_restructuring_requests");

            migrationBuilder.DropColumn(
                name: "ApprovedByUserId",
                table: "loan_application_restructuring_requests");

            migrationBuilder.DropColumn(
                name: "EffectiveDate",
                table: "loan_application_restructuring_requests");

            migrationBuilder.DropColumn(
                name: "ReplacementPrincipalAmount",
                table: "loan_application_restructuring_requests");

            migrationBuilder.DropColumn(
                name: "ReplacementTermMonths",
                table: "loan_application_restructuring_requests");

            migrationBuilder.DropColumn(
                name: "Status",
                table: "loan_application_restructuring_requests");
        }
    }
}
