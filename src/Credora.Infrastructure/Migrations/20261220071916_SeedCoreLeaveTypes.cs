using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SeedCoreLeaveTypes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                INSERT INTO "LeaveTypes"
                    ("Id", "Code", "Name", "IsPaid", "TracksBalance", "AnnualEntitlementDays",
                     "CarryoverCapDays", "IsActive", "CreatedAt", "OrganizationId")
                SELECT
                    md5(organizations."Id"::text || ':' || defaults."Code")::uuid,
                    defaults."Code",
                    defaults."Name",
                    defaults."IsPaid",
                    defaults."TracksBalance",
                    0,
                    0,
                    defaults."IsActive",
                    now(),
                    organizations."Id"
                FROM "organizations" AS organizations
                CROSS JOIN (
                    VALUES
                        ('ANNUAL', 'Annual leave', TRUE, TRUE, FALSE),
                        ('SICK', 'Sick leave', TRUE, TRUE, FALSE),
                        ('UNPAID', 'Unpaid leave', FALSE, FALSE, TRUE)
                ) AS defaults("Code", "Name", "IsPaid", "TracksBalance", "IsActive")
                ON CONFLICT ("OrganizationId", "Code") DO NOTHING;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                """
                DELETE FROM "LeaveTypes" AS leave_type
                WHERE leave_type."Code" IN ('ANNUAL', 'SICK', 'UNPAID')
                  AND leave_type."Id" =
                      md5(leave_type."OrganizationId"::text || ':' || leave_type."Code")::uuid
                  AND NOT EXISTS (
                      SELECT 1
                      FROM "EmployeeLeaveRequests" AS leave_request
                      WHERE leave_request."LeaveTypeId" = leave_type."Id"
                  );
                """);
        }
    }
}
