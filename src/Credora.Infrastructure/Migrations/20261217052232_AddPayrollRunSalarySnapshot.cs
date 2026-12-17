using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddPayrollRunSalarySnapshot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "CalculationBasisVersion",
                table: "payroll_runs",
                type: "character varying(50)",
                maxLength: 50,
                nullable: false,
                defaultValue: "legacy");

            migrationBuilder.AddColumn<string>(
                name: "CurrencyCode",
                table: "payroll_runs",
                type: "character varying(3)",
                maxLength: 3,
                nullable: true);

            migrationBuilder.AddUniqueConstraint(
                name: "AK_payroll_runs_Id_OrganizationId",
                table: "payroll_runs",
                columns: new[] { "Id", "OrganizationId" });

            migrationBuilder.CreateTable(
                name: "payroll_run_salary_lines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    PayrollRunId = table.Column<Guid>(type: "uuid", nullable: false),
                    SalaryStructureId = table.Column<Guid>(type: "uuid", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                    EmployeeNumber = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    EmployeeName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SalaryEffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    BasicPay = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Allowances = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Deductions = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payroll_run_salary_lines", x => x.Id);
                    table.CheckConstraint("CK_payroll_line_allowances", "\"Allowances\" >= 0");
                    table.CheckConstraint("CK_payroll_line_basic_pay", "\"BasicPay\" >= 0");
                    table.CheckConstraint("CK_payroll_line_deductions", "\"Deductions\" >= 0");
                    table.ForeignKey(
                        name: "FK_payroll_run_salary_lines_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payroll_run_salary_lines_payroll_runs_PayrollRunId_Organiza~",
                        columns: x => new { x.PayrollRunId, x.OrganizationId },
                        principalTable: "payroll_runs",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_payroll_run_salary_lines_OrganizationId_PayrollRunId_Employ~",
                table: "payroll_run_salary_lines",
                columns: new[] { "OrganizationId", "PayrollRunId", "EmployeeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payroll_run_salary_lines_PayrollRunId_OrganizationId",
                table: "payroll_run_salary_lines",
                columns: new[] { "PayrollRunId", "OrganizationId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "payroll_run_salary_lines");

            migrationBuilder.DropUniqueConstraint(
                name: "AK_payroll_runs_Id_OrganizationId",
                table: "payroll_runs");

            migrationBuilder.DropColumn(
                name: "CalculationBasisVersion",
                table: "payroll_runs");

            migrationBuilder.DropColumn(
                name: "CurrencyCode",
                table: "payroll_runs");
        }
    }
}
