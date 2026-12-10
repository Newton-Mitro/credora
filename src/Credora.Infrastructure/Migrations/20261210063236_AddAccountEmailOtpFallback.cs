using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountEmailOtpFallback : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AuthenticationMethod",
                table: "refresh_tokens",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                defaultValue: "pwd");

            migrationBuilder.AddColumn<bool>(
                name: "EmailOtpEnabled",
                table: "AspNetUsers",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.Sql("""
                UPDATE refresh_tokens
                SET "AuthenticationMethod" = 'mfa'
                FROM "AspNetUsers"
                WHERE refresh_tokens."UserId" = "AspNetUsers"."Id"
                    AND "AspNetUsers"."TwoFactorEnabled" = TRUE;
                """);

            migrationBuilder.CreateTable(
                name: "MfaEmailOtpChallenges",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CodeHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    LastSentAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SendWindowStartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    SendsInWindow = table.Column<int>(type: "integer", nullable: false),
                    FailedAttempts = table.Column<int>(type: "integer", nullable: false),
                    Version = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_MfaEmailOtpChallenges", x => x.UserId);
                    table.ForeignKey(
                        name: "FK_MfaEmailOtpChallenges_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MfaEmailOtpChallenges");

            migrationBuilder.DropColumn(
                name: "AuthenticationMethod",
                table: "refresh_tokens");

            migrationBuilder.DropColumn(
                name: "EmailOtpEnabled",
                table: "AspNetUsers");
        }
    }
}
