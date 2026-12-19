using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class LoanAutomationRetryJobs : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "loan_due_date_automation_jobs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    RepaymentInstallmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    Action = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    NextAttemptAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ProcessingStartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LastError = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    JournalPostingId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_due_date_automation_jobs", x => x.Id);
                    table.UniqueConstraint("AK_loan_due_date_automation_jobs_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_due_date_automation_jobs_loan_accounts_LoanAccountId_O~",
                        columns: x => new { x.LoanAccountId, x.OrganizationId },
                        principalTable: "loan_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_due_date_automation_jobs_loan_application_repayment_in~",
                        columns: x => new { x.RepaymentInstallmentId, x.OrganizationId },
                        principalTable: "loan_application_repayment_installments",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_loan_due_date_automation_jobs_LoanAccountId_OrganizationId",
                table: "loan_due_date_automation_jobs",
                columns: new[] { "LoanAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_due_date_automation_jobs_OrganizationId_LoanAccountId_~",
                table: "loan_due_date_automation_jobs",
                columns: new[] { "OrganizationId", "LoanAccountId", "RepaymentInstallmentId", "Action" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_due_date_automation_jobs_OrganizationId_Status_NextAtt~",
                table: "loan_due_date_automation_jobs",
                columns: new[] { "OrganizationId", "Status", "NextAttemptAt" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_due_date_automation_jobs_RepaymentInstallmentId_Organi~",
                table: "loan_due_date_automation_jobs",
                columns: new[] { "RepaymentInstallmentId", "OrganizationId" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "loan_due_date_automation_jobs");
        }
    }
}
