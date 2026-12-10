using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMembershipApplicationReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "ReviewNotes",
                table: "membership_applications",
                type: "character varying(1000)",
                maxLength: 1000,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReviewedAt",
                table: "membership_applications",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "ReviewedByUserId",
                table: "membership_applications",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Revision",
                table: "membership_applications",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "SubmittedByUserId",
                table: "membership_applications",
                type: "uuid",
                nullable: true);

            migrationBuilder.Sql("""
                UPDATE membership_applications
                SET "SubmittedByUserId" = COALESCE("UpdatedById", "CreatedById")
                WHERE "Status" = 'Submitted';
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ReviewNotes",
                table: "membership_applications");

            migrationBuilder.DropColumn(
                name: "ReviewedAt",
                table: "membership_applications");

            migrationBuilder.DropColumn(
                name: "ReviewedByUserId",
                table: "membership_applications");

            migrationBuilder.DropColumn(
                name: "Revision",
                table: "membership_applications");

            migrationBuilder.DropColumn(
                name: "SubmittedByUserId",
                table: "membership_applications");
        }
    }
}
