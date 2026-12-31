using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace Credora.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ConsolidatedCredoraBaseline : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AspNetRoles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoles", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUsers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DisplayName = table.Column<string>(type: "text", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    IsPlatformAdministrator = table.Column<bool>(type: "boolean", nullable: false),
                    EmailOtpEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    ProfilePhotoId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProfilePhotoContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedUserName = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    NormalizedEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    EmailConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    PasswordHash = table.Column<string>(type: "text", nullable: true),
                    SecurityStamp = table.Column<string>(type: "text", nullable: true),
                    ConcurrencyStamp = table.Column<string>(type: "text", nullable: true),
                    PhoneNumber = table.Column<string>(type: "text", nullable: true),
                    PhoneNumberConfirmed = table.Column<bool>(type: "boolean", nullable: false),
                    TwoFactorEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    LockoutEnd = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    LockoutEnabled = table.Column<bool>(type: "boolean", nullable: false),
                    AccessFailedCount = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUsers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "audit_events",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ActorUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ActorName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    HttpMethod = table.Column<string>(type: "character varying(12)", maxLength: 12, nullable: false),
                    RouteTemplate = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    ResourceType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ResourceId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    StatusCode = table.Column<int>(type: "integer", nullable: false),
                    IpAddress = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    UserAgent = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    ChangesJson = table.Column<string>(type: "text", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_audit_events", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "fixed_assets",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    SerialNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    LocationId = table.Column<Guid>(type: "uuid", nullable: true),
                    AssetAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccumulatedDepreciationAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    DepreciationExpenseAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    AcquisitionCost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    SalvageValue = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    AccumulatedDepreciation = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PlacedInServiceDate = table.Column<DateOnly>(type: "date", nullable: false),
                    UsefulLifeMonths = table.Column<int>(type: "integer", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fixed_assets", x => x.Id);
                    table.UniqueConstraint("AK_fixed_assets_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                });

            migrationBuilder.CreateTable(
                name: "LeaveCalendarHolidays",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Date = table.Column<DateOnly>(type: "date", nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveCalendarHolidays", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "LeaveTypes",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    IsPaid = table.Column<bool>(type: "boolean", nullable: false),
                    TracksBalance = table.Column<bool>(type: "boolean", nullable: false),
                    AnnualEntitlementDays = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    CarryoverCapDays = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_LeaveTypes", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "OrganizationLeaveCalendars",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkingDaysMask = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_OrganizationLeaveCalendars", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "organizations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    RegistrationNumber = table.Column<string>(type: "text", nullable: true),
                    Address = table.Column<string>(type: "text", nullable: true),
                    Phone = table.Column<string>(type: "text", nullable: true),
                    Email = table.Column<string>(type: "text", nullable: true),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    StaffSeatLimit = table.Column<int>(type: "integer", nullable: false, defaultValue: 10),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organizations", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "AspNetRoleClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClaimType = table.Column<string>(type: "text", nullable: true),
                    ClaimValue = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetRoleClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetRoleClaims_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserClaims",
                columns: table => new
                {
                    Id = table.Column<int>(type: "integer", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ClaimType = table.Column<string>(type: "text", nullable: true),
                    ClaimValue = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserClaims", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AspNetUserClaims_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserLogins",
                columns: table => new
                {
                    LoginProvider = table.Column<string>(type: "text", nullable: false),
                    ProviderKey = table.Column<string>(type: "text", nullable: false),
                    ProviderDisplayName = table.Column<string>(type: "text", nullable: true),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserLogins", x => new { x.LoginProvider, x.ProviderKey });
                    table.ForeignKey(
                        name: "FK_AspNetUserLogins_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserRoles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserRoles", x => new { x.UserId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetRoles_RoleId",
                        column: x => x.RoleId,
                        principalTable: "AspNetRoles",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_AspNetUserRoles_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "AspNetUserTokens",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoginProvider = table.Column<string>(type: "text", nullable: false),
                    Name = table.Column<string>(type: "text", nullable: false),
                    Value = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AspNetUserTokens", x => new { x.UserId, x.LoginProvider, x.Name });
                    table.ForeignKey(
                        name: "FK_AspNetUserTokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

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

            migrationBuilder.CreateTable(
                name: "refresh_tokens",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    AuthenticationMethod = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false, defaultValue: "pwd"),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReplacedByTokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    Version = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_refresh_tokens", x => x.Id);
                    table.ForeignKey(
                        name: "FK_refresh_tokens_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "fixed_asset_depreciation_runs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FixedAssetId = table.Column<Guid>(type: "uuid", nullable: false),
                    DepreciationDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    JournalPostingId = table.Column<Guid>(type: "uuid", nullable: true),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_fixed_asset_depreciation_runs", x => x.Id);
                    table.UniqueConstraint("AK_fixed_asset_depreciation_runs_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_fixed_asset_depreciation_runs_fixed_assets_FixedAssetId_Org~",
                        columns: x => new { x.FixedAssetId, x.OrganizationId },
                        principalTable: "fixed_assets",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "accounting_periods",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IsClosed = table.Column<bool>(type: "boolean", nullable: false),
                    ClosedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ClosedById = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_accounting_periods", x => x.Id);
                    table.UniqueConstraint("AK_accounting_periods_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_accounting_periods_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "chart_of_accounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    AccountType = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    NormalBalance = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    ParentAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    AllowDirectPosting = table.Column<bool>(type: "boolean", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_chart_of_accounts", x => x.Id);
                    table.UniqueConstraint("AK_chart_of_accounts_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_chart_of_accounts_chart_of_accounts_ParentAccountId_Organiz~",
                        columns: x => new { x.ParentAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_chart_of_accounts_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "inventory_items",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    UnitCode = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ValuationMethod = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    UnitCost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ReorderLevel = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventory_items", x => x.Id);
                    table.UniqueConstraint("AK_inventory_items_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.CheckConstraint("CK_inventory_items_reorder_level", "\"ReorderLevel\" >= 0");
                    table.CheckConstraint("CK_inventory_items_unit_cost", "\"UnitCost\" >= 0");
                    table.ForeignKey(
                        name: "FK_inventory_items_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "notification_messages",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Channel = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Recipient = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                    Subject = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Body = table.Column<string>(type: "character varying(4000)", maxLength: 4000, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    AttemptCount = table.Column<int>(type: "integer", nullable: false),
                    NextAttemptAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ProcessingStartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DeliveredAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ProviderReference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    LastError = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    DeliveryOutcomeUnknown = table.Column<bool>(type: "boolean", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notification_messages", x => x.Id);
                    table.UniqueConstraint("AK_notification_messages_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_notification_messages_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_roles",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_roles", x => x.Id);
                    table.UniqueConstraint("AK_organization_roles_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_organization_roles_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "share_products",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    ShareClass = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    UnitValue = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    MinimumSubscriptionUnits = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    MaximumSubscriptionUnits = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    TransferAllowed = table.Column<bool>(type: "boolean", nullable: true),
                    RedemptionAllowed = table.Column<bool>(type: "boolean", nullable: true),
                    MinimumHoldingPeriodDays = table.Column<int>(type: "integer", nullable: true),
                    DividendMethod = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    DividendRatePercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_share_products", x => x.Id);
                    table.UniqueConstraint("AK_share_products_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_share_products_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "stock_locations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Address = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_stock_locations", x => x.Id);
                    table.UniqueConstraint("AK_stock_locations_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_stock_locations_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "suppliers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    ContactName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Phone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    Email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                    Address = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_suppliers", x => x.Id);
                    table.UniqueConstraint("AK_suppliers_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_suppliers_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "branches",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    CashAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    Address = table.Column<string>(type: "text", nullable: true),
                    Phone = table.Column<string>(type: "text", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branches", x => x.Id);
                    table.UniqueConstraint("AK_branches_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_branches_chart_of_accounts_CashAccountId_OrganizationId",
                        columns: x => new { x.CashAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_branches_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "deposit_products",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    DepositLiabilityAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    AnnualInterestRatePercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    InterestCalculationMethod = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    InterestCreditFrequency = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    MinimumBalance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    MaximumBalance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    MinimumTermMonths = table.Column<int>(type: "integer", nullable: true),
                    MaximumTermMonths = table.Column<int>(type: "integer", nullable: true),
                    MaturityInstruction = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    AllowEarlyWithdrawal = table.Column<bool>(type: "boolean", nullable: true),
                    EarlyWithdrawalPenaltyPercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_deposit_products", x => x.Id);
                    table.UniqueConstraint("AK_deposit_products_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_deposit_products_chart_of_accounts_DepositLiabilityAccountI~",
                        columns: x => new { x.DepositLiabilityAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deposit_products_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_products",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Code = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    Type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    LoanReceivableAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    InterestIncomeAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProcessingFeeIncomeAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    LateFeeIncomeAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    WriteOffExpenseAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    AnnualRatePercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    InterestCalculationMethod = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    MinimumTermMonths = table.Column<int>(type: "integer", nullable: true),
                    MaximumTermMonths = table.Column<int>(type: "integer", nullable: true),
                    RepaymentFrequency = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    GracePeriodDays = table.Column<int>(type: "integer", nullable: true),
                    ProcessingFeePercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    LateFeePercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    RequiresGuarantor = table.Column<bool>(type: "boolean", nullable: true),
                    RequiresCollateral = table.Column<bool>(type: "boolean", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_products", x => x.Id);
                    table.UniqueConstraint("AK_loan_products_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_products_chart_of_accounts_InterestIncomeAccountId_Org~",
                        columns: x => new { x.InterestIncomeAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_products_chart_of_accounts_LateFeeIncomeAccountId_Orga~",
                        columns: x => new { x.LateFeeIncomeAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_products_chart_of_accounts_LoanReceivableAccountId_Org~",
                        columns: x => new { x.LoanReceivableAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_products_chart_of_accounts_ProcessingFeeIncomeAccountI~",
                        columns: x => new { x.ProcessingFeeIncomeAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_products_chart_of_accounts_WriteOffExpenseAccountId_Or~",
                        columns: x => new { x.WriteOffExpenseAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_products_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "notification_delivery_attempts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    NotificationMessageId = table.Column<Guid>(type: "uuid", nullable: false),
                    AttemptNumber = table.Column<int>(type: "integer", nullable: false),
                    Outcome = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    StartedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CompletedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ProviderReference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    Error = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_notification_delivery_attempts", x => x.Id);
                    table.ForeignKey(
                        name: "FK_notification_delivery_attempts_notification_messages_Notifi~",
                        columns: x => new { x.NotificationMessageId, x.OrganizationId },
                        principalTable: "notification_messages",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_notification_delivery_attempts_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_role_permissions",
                columns: table => new
                {
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    PermissionCode = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_role_permissions", x => new { x.OrganizationId, x.RoleId, x.PermissionCode });
                    table.ForeignKey(
                        name: "FK_organization_role_permissions_organization_roles_RoleId_Org~",
                        columns: x => new { x.RoleId, x.OrganizationId },
                        principalTable: "organization_roles",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "share_product_policy_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ShareProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ShareClass = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    UnitValue = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    MinimumSubscriptionUnits = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    MaximumSubscriptionUnits = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    TransferAllowed = table.Column<bool>(type: "boolean", nullable: true),
                    RedemptionAllowed = table.Column<bool>(type: "boolean", nullable: true),
                    MinimumHoldingPeriodDays = table.Column<int>(type: "integer", nullable: true),
                    DividendMethod = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    DividendRatePercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_share_product_policy_versions", x => x.Id);
                    table.UniqueConstraint("AK_share_product_policy_versions_Id_OrganizationId_ShareProduc~", x => new { x.Id, x.OrganizationId, x.ShareProductId });
                    table.ForeignKey(
                        name: "FK_share_product_policy_versions_share_products_ShareProductId~",
                        columns: x => new { x.ShareProductId, x.OrganizationId },
                        principalTable: "share_products",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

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
                name: "branch_business_days",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: false),
                    BusinessDate = table.Column<DateOnly>(type: "date", nullable: false),
                    OpenedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    OpenedById = table.Column<Guid>(type: "uuid", nullable: true),
                    ClosedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ClosedById = table.Column<Guid>(type: "uuid", nullable: true),
                    IsClosed = table.Column<bool>(type: "boolean", nullable: false),
                    ExpectedCashTotal = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    CountedCashTotal = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    CashVarianceTotal = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    CashVarianceCount = table.Column<int>(type: "integer", nullable: true),
                    CashVarianceAcknowledgementReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_branch_business_days", x => x.Id);
                    table.UniqueConstraint("AK_branch_business_days_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_branch_business_days_branches_BranchId_OrganizationId",
                        columns: x => new { x.BranchId, x.OrganizationId },
                        principalTable: "branches",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_branch_business_days_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    CustomerType = table.Column<int>(type: "integer", nullable: false),
                    OrganizationName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    FirstName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    LastName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    DateOfBirth = table.Column<DateOnly>(type: "date", nullable: true),
                    NationalId = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    PassportNumber = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Phone = table.Column<string>(type: "text", nullable: true),
                    Email = table.Column<string>(type: "text", nullable: true),
                    Address = table.Column<string>(type: "text", nullable: true),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customers", x => x.Id);
                    table.UniqueConstraint("AK_customers_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_customers_branches_BranchId_OrganizationId",
                        columns: x => new { x.BranchId, x.OrganizationId },
                        principalTable: "branches",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customers_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "employees",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    EmployeeNumber = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                    Phone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    JoinedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    SeparatedOn = table.Column<DateOnly>(type: "date", nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_employees", x => x.Id);
                    table.UniqueConstraint("AK_employees_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_employees_branches_BranchId_OrganizationId",
                        columns: x => new { x.BranchId, x.OrganizationId },
                        principalTable: "branches",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_employees_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_invitations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    NormalizedEmail = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    DisplayName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    TokenHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    AcceptedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RevokedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_invitations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_organization_invitations_branches_BranchId_OrganizationId",
                        columns: x => new { x.BranchId, x.OrganizationId },
                        principalTable: "branches",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_invitations_organization_roles_RoleId_Organiza~",
                        columns: x => new { x.RoleId, x.OrganizationId },
                        principalTable: "organization_roles",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_user_assignments",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_user_assignments", x => new { x.UserId, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_organization_user_assignments_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_organization_user_assignments_branches_BranchId_Organizatio~",
                        columns: x => new { x.BranchId, x.OrganizationId },
                        principalTable: "branches",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_user_assignments_organization_roles_RoleId_Org~",
                        columns: x => new { x.RoleId, x.OrganizationId },
                        principalTable: "organization_roles",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payroll_runs",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    Reference = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                    PeriodStart = table.Column<DateOnly>(type: "date", nullable: false),
                    PeriodEnd = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CalculationBasisVersion = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false, defaultValue: "legacy"),
                    GrossPay = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Deductions = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    NetPay = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    SubmittedById = table.Column<Guid>(type: "uuid", nullable: true),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResolvedById = table.Column<Guid>(type: "uuid", nullable: true),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResolutionNotes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payroll_runs", x => x.Id);
                    table.UniqueConstraint("AK_payroll_runs_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_payroll_runs_branches_BranchId_OrganizationId",
                        columns: x => new { x.BranchId, x.OrganizationId },
                        principalTable: "branches",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payroll_runs_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "deposit_product_policy_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DepositProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    Type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    AnnualInterestRatePercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    InterestCalculationMethod = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    InterestCreditFrequency = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    MinimumBalance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    MaximumBalance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    MinimumTermMonths = table.Column<int>(type: "integer", nullable: true),
                    MaximumTermMonths = table.Column<int>(type: "integer", nullable: true),
                    MaturityInstruction = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    AllowEarlyWithdrawal = table.Column<bool>(type: "boolean", nullable: true),
                    EarlyWithdrawalPenaltyPercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_deposit_product_policy_versions", x => x.Id);
                    table.UniqueConstraint("AK_deposit_product_policy_versions_Id_OrganizationId_DepositPr~", x => new { x.Id, x.OrganizationId, x.DepositProductId });
                    table.ForeignKey(
                        name: "FK_deposit_product_policy_versions_deposit_products_DepositPro~",
                        columns: x => new { x.DepositProductId, x.OrganizationId },
                        principalTable: "deposit_products",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_product_policy_versions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    EffectiveFrom = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EffectiveTo = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    AnnualRatePercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    InterestCalculationMethod = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    MinimumTermMonths = table.Column<int>(type: "integer", nullable: true),
                    MaximumTermMonths = table.Column<int>(type: "integer", nullable: true),
                    RepaymentFrequency = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    GracePeriodDays = table.Column<int>(type: "integer", nullable: true),
                    ProcessingFeePercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    LateFeePercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    RequiresGuarantor = table.Column<bool>(type: "boolean", nullable: true),
                    RequiresCollateral = table.Column<bool>(type: "boolean", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_product_policy_versions", x => x.Id);
                    table.UniqueConstraint("AK_loan_product_policy_versions_Id_OrganizationId_LoanProductId", x => new { x.Id, x.OrganizationId, x.LoanProductId });
                    table.ForeignKey(
                        name: "FK_loan_product_policy_versions_loan_products_LoanProductId_Or~",
                        columns: x => new { x.LoanProductId, x.OrganizationId },
                        principalTable: "loan_products",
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
                    UnitPrice = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    LineAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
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

            migrationBuilder.CreateTable(
                name: "teller_sessions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchBusinessDayId = table.Column<Guid>(type: "uuid", nullable: false),
                    TellerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    OpenedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    OpeningCash = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ClosingCash = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    CashVariance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    VarianceReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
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

            migrationBuilder.CreateTable(
                name: "customer_activities",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ActivityType = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_activities", x => x.Id);
                    table.ForeignKey(
                        name: "FK_customer_activities_customers_CustomerId_OrganizationId",
                        columns: x => new { x.CustomerId, x.OrganizationId },
                        principalTable: "customers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "customer_addresses",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    AddressType = table.Column<int>(type: "integer", nullable: false),
                    Line1 = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Line2 = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    City = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    District = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    Region = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    PostalCode = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    CountryCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_addresses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_customer_addresses_customers_CustomerId_OrganizationId",
                        columns: x => new { x.CustomerId, x.OrganizationId },
                        principalTable: "customers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "customer_documents",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Title = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ContentType = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    SizeBytes = table.Column<long>(type: "bigint", nullable: false),
                    Sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_documents", x => x.Id);
                    table.ForeignKey(
                        name: "FK_customer_documents_customers_CustomerId_OrganizationId",
                        columns: x => new { x.CustomerId, x.OrganizationId },
                        principalTable: "customers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "customer_kyc_reviews",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ReviewerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    Decision = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    EvidenceSummary = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_kyc_reviews", x => x.Id);
                    table.ForeignKey(
                        name: "FK_customer_kyc_reviews_AspNetUsers_ReviewerUserId",
                        column: x => x.ReviewerUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_customer_kyc_reviews_customers_CustomerId_OrganizationId",
                        columns: x => new { x.CustomerId, x.OrganizationId },
                        principalTable: "customers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "customer_related_parties",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    PartyType = table.Column<int>(type: "integer", nullable: false),
                    Name = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: false),
                    Relationship = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Email = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: true),
                    Phone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_customer_related_parties", x => x.Id);
                    table.ForeignKey(
                        name: "FK_customer_related_parties_customers_CustomerId_OrganizationId",
                        columns: x => new { x.CustomerId, x.OrganizationId },
                        principalTable: "customers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "members",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    MemberNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    ActivatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_members", x => x.Id);
                    table.UniqueConstraint("AK_members_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_members_customers_CustomerId_OrganizationId",
                        columns: x => new { x.CustomerId, x.OrganizationId },
                        principalTable: "customers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_members_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "membership_applications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    ApplicationNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SubmittedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReviewNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    FinalReviewedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    FinalReviewedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    FinalReviewNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_membership_applications", x => x.Id);
                    table.UniqueConstraint("AK_membership_applications_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_membership_applications_customers_CustomerId_OrganizationId",
                        columns: x => new { x.CustomerId, x.OrganizationId },
                        principalTable: "customers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "attendance_records",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                    WorkDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_attendance_records", x => x.Id);
                    table.ForeignKey(
                        name: "FK_attendance_records_employees_EmployeeId_OrganizationId",
                        columns: x => new { x.EmployeeId, x.OrganizationId },
                        principalTable: "employees",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_attendance_records_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EmployeeLeaveRequests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                    LeaveTypeId = table.Column<Guid>(type: "uuid", nullable: false),
                    StartDate = table.Column<DateOnly>(type: "date", nullable: false),
                    EndDate = table.Column<DateOnly>(type: "date", nullable: false),
                    IsHalfDay = table.Column<bool>(type: "boolean", nullable: false),
                    DaysRequested = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<int>(type: "integer", nullable: false),
                    SubmittedById = table.Column<Guid>(type: "uuid", nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ResolvedById = table.Column<Guid>(type: "uuid", nullable: true),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResolutionNotes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeLeaveRequests", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmployeeLeaveRequests_LeaveTypes_LeaveTypeId",
                        column: x => x.LeaveTypeId,
                        principalTable: "LeaveTypes",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_EmployeeLeaveRequests_employees_EmployeeId",
                        column: x => x.EmployeeId,
                        principalTable: "employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "salary_structures",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    EmployeeId = table.Column<Guid>(type: "uuid", nullable: false),
                    BasicPay = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    HousingAllowance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    TransportAllowance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    MedicalAllowance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    OtherAllowances = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PensionDeduction = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    TaxDeduction = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    LoanDeduction = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    OtherDeductions = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    EffectiveFrom = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_salary_structures", x => x.Id);
                    table.CheckConstraint("CK_salary_basic_pay", "\"BasicPay\" >= 0");
                    table.CheckConstraint("CK_salary_housing_allowance", "\"HousingAllowance\" >= 0");
                    table.CheckConstraint("CK_salary_loan_deduction", "\"LoanDeduction\" >= 0");
                    table.CheckConstraint("CK_salary_medical_allowance", "\"MedicalAllowance\" >= 0");
                    table.CheckConstraint("CK_salary_other_allowances", "\"OtherAllowances\" >= 0");
                    table.CheckConstraint("CK_salary_other_deductions", "\"OtherDeductions\" >= 0");
                    table.CheckConstraint("CK_salary_pension_deduction", "\"PensionDeduction\" >= 0");
                    table.CheckConstraint("CK_salary_tax_deduction", "\"TaxDeduction\" >= 0");
                    table.CheckConstraint("CK_salary_transport_allowance", "\"TransportAllowance\" >= 0");
                    table.ForeignKey(
                        name: "FK_salary_structures_employees_EmployeeId_OrganizationId",
                        columns: x => new { x.EmployeeId, x.OrganizationId },
                        principalTable: "employees",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_salary_structures_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "organization_user_assignment_roles",
                columns: table => new
                {
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RoleId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_organization_user_assignment_roles", x => new { x.UserId, x.OrganizationId, x.RoleId });
                    table.ForeignKey(
                        name: "FK_organization_user_assignment_roles_organization_roles_RoleI~",
                        columns: x => new { x.RoleId, x.OrganizationId },
                        principalTable: "organization_roles",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_organization_user_assignment_roles_organization_user_assign~",
                        columns: x => new { x.UserId, x.OrganizationId },
                        principalTable: "organization_user_assignments",
                        principalColumns: new[] { "UserId", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                });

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
                    HousingAllowance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    TransportAllowance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    MedicalAllowance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    OtherAllowances = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PensionDeduction = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    TaxDeduction = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    LoanDeduction = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    OtherDeductions = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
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
                    table.CheckConstraint("CK_payroll_line_basic_pay", "\"BasicPay\" >= 0");
                    table.CheckConstraint("CK_payroll_line_housing_allowance", "\"HousingAllowance\" >= 0");
                    table.CheckConstraint("CK_payroll_line_loan_deduction", "\"LoanDeduction\" >= 0");
                    table.CheckConstraint("CK_payroll_line_medical_allowance", "\"MedicalAllowance\" >= 0");
                    table.CheckConstraint("CK_payroll_line_other_allowances", "\"OtherAllowances\" >= 0");
                    table.CheckConstraint("CK_payroll_line_other_deductions", "\"OtherDeductions\" >= 0");
                    table.CheckConstraint("CK_payroll_line_pension_deduction", "\"PensionDeduction\" >= 0");
                    table.CheckConstraint("CK_payroll_line_tax_deduction", "\"TaxDeduction\" >= 0");
                    table.CheckConstraint("CK_payroll_line_transport_allowance", "\"TransportAllowance\" >= 0");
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

            migrationBuilder.CreateTable(
                name: "deposit_accounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    DepositProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    DepositProductPolicyVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountReference = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    OpeningBalance = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_deposit_accounts", x => x.Id);
                    table.UniqueConstraint("AK_deposit_accounts_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.UniqueConstraint("AK_deposit_accounts_Id_OrganizationId_DepositProductId", x => new { x.Id, x.OrganizationId, x.DepositProductId });
                    table.ForeignKey(
                        name: "FK_deposit_accounts_branches_BranchId_OrganizationId",
                        columns: x => new { x.BranchId, x.OrganizationId },
                        principalTable: "branches",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deposit_accounts_customers_CustomerId_OrganizationId",
                        columns: x => new { x.CustomerId, x.OrganizationId },
                        principalTable: "customers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deposit_accounts_deposit_product_policy_versions_DepositPro~",
                        columns: x => new { x.DepositProductPolicyVersionId, x.OrganizationId, x.DepositProductId },
                        principalTable: "deposit_product_policy_versions",
                        principalColumns: new[] { "Id", "OrganizationId", "DepositProductId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deposit_accounts_deposit_products_DepositProductId_Organiza~",
                        columns: x => new { x.DepositProductId, x.OrganizationId },
                        principalTable: "deposit_products",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_applications",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanProductPolicyVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApplicationNumber = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    RequestedAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Purpose = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    SubmittedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    SubmittedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_applications", x => x.Id);
                    table.UniqueConstraint("AK_loan_applications_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_applications_branches_BranchId_OrganizationId",
                        columns: x => new { x.BranchId, x.OrganizationId },
                        principalTable: "branches",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_applications_customers_CustomerId_OrganizationId",
                        columns: x => new { x.CustomerId, x.OrganizationId },
                        principalTable: "customers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_applications_loan_product_policy_versions_LoanProductP~",
                        columns: x => new { x.LoanProductPolicyVersionId, x.OrganizationId, x.LoanProductId },
                        principalTable: "loan_product_policy_versions",
                        principalColumns: new[] { "Id", "OrganizationId", "LoanProductId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_applications_loan_products_LoanProductId_OrganizationId",
                        columns: x => new { x.LoanProductId, x.OrganizationId },
                        principalTable: "loan_products",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "inventory_stock_movements",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InventoryItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    SourceLocationId = table.Column<Guid>(type: "uuid", nullable: true),
                    DestinationLocationId = table.Column<Guid>(type: "uuid", nullable: true),
                    SupplierId = table.Column<Guid>(type: "uuid", nullable: true),
                    PurchaseOrderLineId = table.Column<Guid>(type: "uuid", nullable: true),
                    Type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    UnitCost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ValuationAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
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
                    table.UniqueConstraint("AK_inventory_stock_movements_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.CheckConstraint("CK_inventory_stock_movements_locations", "(\"Type\" IN ('SupplierReceipt', 'AdjustmentIncrease', 'CustomerReturn') AND \"SourceLocationId\" IS NULL AND \"DestinationLocationId\" IS NOT NULL) OR (\"Type\" IN ('Issue', 'AdjustmentDecrease', 'SupplierReturn') AND \"SourceLocationId\" IS NOT NULL AND \"DestinationLocationId\" IS NULL) OR (\"Type\" = 'Transfer' AND \"SourceLocationId\" IS NOT NULL AND \"DestinationLocationId\" IS NOT NULL AND \"SourceLocationId\" <> \"DestinationLocationId\")");
                    table.CheckConstraint("CK_inventory_stock_movements_quantity", "\"Quantity\" > 0");
                    table.ForeignKey(
                        name: "FK_inventory_stock_movements_inventory_items_InventoryItemId_O~",
                        columns: x => new { x.InventoryItemId, x.OrganizationId },
                        principalTable: "inventory_items",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_stock_movements_inventory_purchase_order_lines_Pu~",
                        columns: x => new { x.PurchaseOrderLineId, x.OrganizationId },
                        principalTable: "inventory_purchase_order_lines",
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

            migrationBuilder.CreateTable(
                name: "member_portal_accounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    MemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    IsActive = table.Column<bool>(type: "boolean", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_member_portal_accounts", x => x.Id);
                    table.UniqueConstraint("AK_member_portal_accounts_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_member_portal_accounts_customers_CustomerId_OrganizationId",
                        columns: x => new { x.CustomerId, x.OrganizationId },
                        principalTable: "customers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_member_portal_accounts_members_MemberId_OrganizationId",
                        columns: x => new { x.MemberId, x.OrganizationId },
                        principalTable: "members",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_member_portal_accounts_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "share_accounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    ShareProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountReference = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    OpenedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    OpenedById = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_share_accounts", x => x.Id);
                    table.UniqueConstraint("AK_share_accounts_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_share_accounts_members_MemberId_OrganizationId",
                        columns: x => new { x.MemberId, x.OrganizationId },
                        principalTable: "members",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_share_accounts_share_products_ShareProductId_OrganizationId",
                        columns: x => new { x.ShareProductId, x.OrganizationId },
                        principalTable: "share_products",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "share_subscriptions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    MembershipApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    ShareProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    ShareProductPolicyVersionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Units = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    UnitValue = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    TotalValue = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    DecidedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    DecisionNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_share_subscriptions", x => x.Id);
                    table.UniqueConstraint("AK_share_subscriptions_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_share_subscriptions_membership_applications_MembershipAppli~",
                        columns: x => new { x.MembershipApplicationId, x.OrganizationId },
                        principalTable: "membership_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_share_subscriptions_share_product_policy_versions_ShareProd~",
                        columns: x => new { x.ShareProductPolicyVersionId, x.OrganizationId, x.ShareProductId },
                        principalTable: "share_product_policy_versions",
                        principalColumns: new[] { "Id", "OrganizationId", "ShareProductId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_share_subscriptions_share_products_ShareProductId_Organizat~",
                        columns: x => new { x.ShareProductId, x.OrganizationId },
                        principalTable: "share_products",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "EmployeeLeaveRequestYearAllocations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LeaveRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    LeaveYear = table.Column<int>(type: "integer", nullable: false),
                    DaysRequested = table.Column<decimal>(type: "numeric(6,2)", precision: 6, scale: 2, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EmployeeLeaveRequestYearAllocations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_EmployeeLeaveRequestYearAllocations_EmployeeLeaveRequests_L~",
                        column: x => x.LeaveRequestId,
                        principalTable: "EmployeeLeaveRequests",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "deposit_account_opening_decisions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DepositAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Decision = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ApproverUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_deposit_account_opening_decisions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_deposit_account_opening_decisions_AspNetUsers_ApproverUserId",
                        column: x => x.ApproverUserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deposit_account_opening_decisions_deposit_accounts_DepositA~",
                        columns: x => new { x.DepositAccountId, x.OrganizationId },
                        principalTable: "deposit_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_accounts",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanProductId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanProductPolicyVersionId = table.Column<Guid>(type: "uuid", nullable: true),
                    LoanReceivableAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    InterestIncomeAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    ProcessingFeeIncomeAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    LateFeeIncomeAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    WriteOffExpenseAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    AccountReference = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    DisbursedPrincipal = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PrincipalOutstanding = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    AccruedInterest = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    OutstandingCharges = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    OpenedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    OpenedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_accounts", x => x.Id);
                    table.UniqueConstraint("AK_loan_accounts_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_accounts_branches_BranchId_OrganizationId",
                        columns: x => new { x.BranchId, x.OrganizationId },
                        principalTable: "branches",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_accounts_chart_of_accounts_InterestIncomeAccountId_Org~",
                        columns: x => new { x.InterestIncomeAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_accounts_chart_of_accounts_LateFeeIncomeAccountId_Orga~",
                        columns: x => new { x.LateFeeIncomeAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_accounts_chart_of_accounts_LoanReceivableAccountId_Org~",
                        columns: x => new { x.LoanReceivableAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_accounts_chart_of_accounts_ProcessingFeeIncomeAccountI~",
                        columns: x => new { x.ProcessingFeeIncomeAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_accounts_chart_of_accounts_WriteOffExpenseAccountId_Or~",
                        columns: x => new { x.WriteOffExpenseAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_accounts_customers_CustomerId_OrganizationId",
                        columns: x => new { x.CustomerId, x.OrganizationId },
                        principalTable: "customers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_accounts_loan_applications_LoanApplicationId_Organizat~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_accounts_loan_product_policy_versions_LoanProductPolic~",
                        columns: x => new { x.LoanProductPolicyVersionId, x.OrganizationId, x.LoanProductId },
                        principalTable: "loan_product_policy_versions",
                        principalColumns: new[] { "Id", "OrganizationId", "LoanProductId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_accounts_loan_products_LoanProductId_OrganizationId",
                        columns: x => new { x.LoanProductId, x.OrganizationId },
                        principalTable: "loan_products",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_application_approvals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Decision = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ApproverUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_approvals", x => x.Id);
                    table.ForeignKey(
                        name: "FK_loan_application_approvals_loan_applications_LoanApplicatio~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_application_guarantors",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    GuarantorCustomerId = table.Column<Guid>(type: "uuid", nullable: false),
                    Relationship = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_guarantors", x => x.Id);
                    table.ForeignKey(
                        name: "FK_loan_application_guarantors_customers_GuarantorCustomerId_O~",
                        columns: x => new { x.GuarantorCustomerId, x.OrganizationId },
                        principalTable: "customers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_guarantors_loan_applications_LoanApplicati~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_application_repayment_schedules",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    TotalPrincipal = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    TotalInterest = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    LateFeePercent = table.Column<decimal>(type: "numeric(7,4)", precision: 7, scale: 4, nullable: true),
                    TermMonths = table.Column<int>(type: "integer", nullable: true),
                    GracePeriodDays = table.Column<int>(type: "integer", nullable: false),
                    InterestCalculationMethod = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    RepaymentFrequency = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    PolicyGenerated = table.Column<bool>(type: "boolean", nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_repayment_schedules", x => x.Id);
                    table.UniqueConstraint("AK_loan_application_repayment_schedules_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_application_repayment_schedules_loan_applications_Loan~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_application_restructuring_requests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RequestNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ReplacementPrincipalAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    ReplacementTermMonths = table.Column<int>(type: "integer", nullable: true),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: true),
                    ApprovedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ApprovalNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_restructuring_requests", x => x.Id);
                    table.UniqueConstraint("AK_loan_application_restructuring_requests_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_application_restructuring_requests_loan_applications_L~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_application_sanctions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SanctionedAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    TermMonths = table.Column<int>(type: "integer", nullable: true),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    SanctionedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    SanctionedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_sanctions", x => x.Id);
                    table.ForeignKey(
                        name: "FK_loan_application_sanctions_loan_applications_LoanApplicatio~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_eligibility_assessments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Decision = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    ReviewerUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_eligibility_assessments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_loan_eligibility_assessments_loan_applications_LoanApplicat~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "inventory_valuation_lots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    InventoryItemId = table.Column<Guid>(type: "uuid", nullable: false),
                    StockLocationId = table.Column<Guid>(type: "uuid", nullable: true),
                    PurchaseOrderLineId = table.Column<Guid>(type: "uuid", nullable: true),
                    SourceMovementId = table.Column<Guid>(type: "uuid", nullable: false),
                    Quantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    RemainingQuantity = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    UnitCost = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ValuationAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ReceivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_inventory_valuation_lots", x => x.Id);
                    table.UniqueConstraint("AK_inventory_valuation_lots_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_inventory_valuation_lots_inventory_items_InventoryItemId_Or~",
                        columns: x => new { x.InventoryItemId, x.OrganizationId },
                        principalTable: "inventory_items",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_valuation_lots_inventory_purchase_order_lines_Pur~",
                        columns: x => new { x.PurchaseOrderLineId, x.OrganizationId },
                        principalTable: "inventory_purchase_order_lines",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_valuation_lots_inventory_stock_movements_SourceMo~",
                        columns: x => new { x.SourceMovementId, x.OrganizationId },
                        principalTable: "inventory_stock_movements",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_inventory_valuation_lots_stock_locations_StockLocationId_Or~",
                        columns: x => new { x.StockLocationId, x.OrganizationId },
                        principalTable: "stock_locations",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_application_collateral",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerCustomerId = table.Column<Guid>(type: "uuid", nullable: true),
                    Type = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    Description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    Source = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false, defaultValue: "Other"),
                    ShareAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    DepositAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    PledgedAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: true),
                    PledgedCurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: true),
                    ReleasedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReleasedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReleaseNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_collateral", x => x.Id);
                    table.ForeignKey(
                        name: "FK_loan_application_collateral_customers_OwnerCustomerId_Organ~",
                        columns: x => new { x.OwnerCustomerId, x.OrganizationId },
                        principalTable: "customers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_collateral_deposit_accounts_DepositAccount~",
                        columns: x => new { x.DepositAccountId, x.OrganizationId },
                        principalTable: "deposit_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_collateral_loan_applications_LoanApplicati~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_collateral_share_accounts_ShareAccountId_O~",
                        columns: x => new { x.ShareAccountId, x.OrganizationId },
                        principalTable: "share_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "share_subscription_decision_records",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ShareSubscriptionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Decision = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    DecidedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    DecidedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_share_subscription_decision_records", x => x.Id);
                    table.ForeignKey(
                        name: "FK_share_subscription_decision_records_share_subscriptions_Sha~",
                        columns: x => new { x.ShareSubscriptionId, x.OrganizationId },
                        principalTable: "share_subscriptions",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_account_lifecycle_actions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    EffectiveDate = table.Column<DateOnly>(type: "date", nullable: false),
                    FundingAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ApprovedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ApprovalNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    RejectedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    RejectedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RejectionReason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    WaivedAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    JournalPostingId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_account_lifecycle_actions", x => x.Id);
                    table.UniqueConstraint("AK_loan_account_lifecycle_actions_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_account_lifecycle_actions_loan_accounts_LoanAccountId_~",
                        columns: x => new { x.LoanAccountId, x.OrganizationId },
                        principalTable: "loan_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_account_lifecycle_actions_loan_applications_LoanApplic~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_arrears_snapshots",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    SnapshotDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PrincipalOverdue = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    InterestOverdue = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ChargesOverdue = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    DaysPastDue = table.Column<int>(type: "integer", nullable: false),
                    ArrearsBucket = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_arrears_snapshots", x => x.Id);
                    table.UniqueConstraint("AK_loan_arrears_snapshots_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_arrears_snapshots_loan_accounts_LoanAccountId_Organiza~",
                        columns: x => new { x.LoanAccountId, x.OrganizationId },
                        principalTable: "loan_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_arrears_snapshots_loan_applications_LoanApplicationId_~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_application_repayment_installments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RepaymentScheduleId = table.Column<Guid>(type: "uuid", nullable: false),
                    InstallmentNumber = table.Column<int>(type: "integer", nullable: false),
                    DueDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PrincipalAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    InterestAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    LateFeeAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_repayment_installments", x => x.Id);
                    table.UniqueConstraint("AK_loan_application_repayment_installments_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_application_repayment_installments_loan_application_re~",
                        columns: x => new { x.RepaymentScheduleId, x.OrganizationId },
                        principalTable: "loan_application_repayment_schedules",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_application_restructuring_assessments",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RestructuringRequestId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    AssessedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    AssessmentNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_restructuring_assessments", x => x.Id);
                    table.ForeignKey(
                        name: "FK_loan_application_restructuring_assessments_loan_application~",
                        columns: x => new { x.RestructuringRequestId, x.OrganizationId },
                        principalTable: "loan_application_restructuring_requests",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_application_repayment_entries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    InstallmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PaymentDate = table.Column<DateOnly>(type: "date", nullable: false),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Channel = table.Column<int>(type: "integer", nullable: false),
                    FundingAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    TellerSessionId = table.Column<Guid>(type: "uuid", nullable: true),
                    BankTransferReference = table.Column<string>(type: "text", nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    IsReversed = table.Column<bool>(type: "boolean", nullable: false),
                    ReversalJournalPostingId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReversedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReversedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_repayment_entries", x => x.Id);
                    table.UniqueConstraint("AK_loan_application_repayment_entries_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_application_repayment_entries_loan_application_repayme~",
                        columns: x => new { x.InstallmentId, x.OrganizationId },
                        principalTable: "loan_application_repayment_installments",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_repayment_entries_loan_applications_LoanAp~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_charge_reversals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    RepaymentInstallmentId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ReversalDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ApprovedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ApprovalNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    JournalPostingId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_charge_reversals", x => x.Id);
                    table.UniqueConstraint("AK_loan_charge_reversals_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_charge_reversals_loan_accounts_LoanAccountId_Organizat~",
                        columns: x => new { x.LoanAccountId, x.OrganizationId },
                        principalTable: "loan_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_charge_reversals_loan_application_repayment_installmen~",
                        columns: x => new { x.RepaymentInstallmentId, x.OrganizationId },
                        principalTable: "loan_application_repayment_installments",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_charge_reversals_loan_applications_LoanApplicationId_O~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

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

            migrationBuilder.CreateTable(
                name: "loan_application_repayment_receipt_confirmations",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RepaymentEntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConfirmedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    ConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    EvidenceNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_repayment_receipt_confirmations", x => x.Id);
                    table.ForeignKey(
                        name: "FK_loan_application_repayment_receipt_confirmations_loan_appli~",
                        columns: x => new { x.RepaymentEntryId, x.OrganizationId },
                        principalTable: "loan_application_repayment_entries",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_application_repayment_reversals",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    RepaymentEntryId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ReversalDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Reason = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ApprovedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ApprovalNotes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    JournalPostingId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_repayment_reversals", x => x.Id);
                    table.UniqueConstraint("AK_loan_application_repayment_reversals_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_application_repayment_reversals_loan_application_repay~",
                        columns: x => new { x.RepaymentEntryId, x.OrganizationId },
                        principalTable: "loan_application_repayment_entries",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_repayment_reversals_loan_applications_Loan~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "deposit_cash_transactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    DepositAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    TellerSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    DepositLiabilityAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Type = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Reference = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RecordedById = table.Column<Guid>(type: "uuid", nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResolvedById = table.Column<Guid>(type: "uuid", nullable: true),
                    RejectionReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    JournalPostingId = table.Column<Guid>(type: "uuid", nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_deposit_cash_transactions", x => x.Id);
                    table.UniqueConstraint("AK_deposit_cash_transactions_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.CheckConstraint("CK_deposit_cash_transactions_amount", "\"Amount\" > 0");
                    table.CheckConstraint("CK_deposit_cash_transactions_resolution", "(\"Status\" = 'PendingApproval' AND \"ResolvedAt\" IS NULL AND \"ResolvedById\" IS NULL AND \"JournalPostingId\" IS NULL AND \"RejectionReason\" IS NULL) OR (\"Status\" = 'Posted' AND \"ResolvedAt\" IS NOT NULL AND \"ResolvedById\" IS NOT NULL AND \"JournalPostingId\" IS NOT NULL AND \"RejectionReason\" IS NULL) OR (\"Status\" = 'Rejected' AND \"ResolvedAt\" IS NOT NULL AND \"ResolvedById\" IS NOT NULL AND \"JournalPostingId\" IS NULL AND \"RejectionReason\" IS NOT NULL)");
                    table.ForeignKey(
                        name: "FK_deposit_cash_transactions_chart_of_accounts_CashAccountId_O~",
                        columns: x => new { x.CashAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deposit_cash_transactions_chart_of_accounts_DepositLiabilit~",
                        columns: x => new { x.DepositLiabilityAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deposit_cash_transactions_deposit_accounts_DepositAccountId~",
                        columns: x => new { x.DepositAccountId, x.OrganizationId },
                        principalTable: "deposit_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deposit_cash_transactions_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_deposit_cash_transactions_teller_sessions_TellerSessionId_O~",
                        columns: x => new { x.TellerSessionId, x.OrganizationId },
                        principalTable: "teller_sessions",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "journal_ledger_entries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    JournalPostingId = table.Column<Guid>(type: "uuid", nullable: false),
                    JournalVoucherLineId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChartOfAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Side = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Description = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_ledger_entries", x => x.Id);
                    table.ForeignKey(
                        name: "FK_journal_ledger_entries_branches_BranchId_OrganizationId",
                        columns: x => new { x.BranchId, x.OrganizationId },
                        principalTable: "branches",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_ledger_entries_chart_of_accounts_ChartOfAccountId_O~",
                        columns: x => new { x.ChartOfAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_ledger_entries_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "journal_postings",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    JournalVoucherId = table.Column<Guid>(type: "uuid", nullable: false),
                    PostingDate = table.Column<DateOnly>(type: "date", nullable: false),
                    PostedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    PostedById = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_postings", x => x.Id);
                    table.UniqueConstraint("AK_journal_postings_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_journal_postings_branches_BranchId_OrganizationId",
                        columns: x => new { x.BranchId, x.OrganizationId },
                        principalTable: "branches",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_postings_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "journal_vouchers",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    BranchId = table.Column<Guid>(type: "uuid", nullable: true),
                    TransactionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Description = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    Reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Status = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                    ReversalOfPostingId = table.Column<Guid>(type: "uuid", nullable: true),
                    ReversalReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_vouchers", x => x.Id);
                    table.UniqueConstraint("AK_journal_vouchers_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_journal_vouchers_branches_BranchId_OrganizationId",
                        columns: x => new { x.BranchId, x.OrganizationId },
                        principalTable: "branches",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_vouchers_journal_postings_ReversalOfPostingId_Organ~",
                        columns: x => new { x.ReversalOfPostingId, x.OrganizationId },
                        principalTable: "journal_postings",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_vouchers_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_application_disbursement_requests",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Channel = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    LoanReceivableAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    FundingAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    TellerSessionId = table.Column<Guid>(type: "uuid", nullable: true),
                    BankTransferReference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    BankTransferDate = table.Column<DateOnly>(type: "date", nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    RequestedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResolvedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    RejectionReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    JournalPostingId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_disbursement_requests", x => x.Id);
                    table.UniqueConstraint("AK_loan_application_disbursement_requests_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_application_disbursement_requests_chart_of_accounts_Fu~",
                        columns: x => new { x.FundingAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_disbursement_requests_chart_of_accounts_Lo~",
                        columns: x => new { x.LoanReceivableAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_disbursement_requests_journal_postings_Jou~",
                        columns: x => new { x.JournalPostingId, x.OrganizationId },
                        principalTable: "journal_postings",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_disbursement_requests_loan_applications_Lo~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_disbursement_requests_teller_sessions_Tell~",
                        columns: x => new { x.TellerSessionId, x.OrganizationId },
                        principalTable: "teller_sessions",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "payment_transactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    CustomerId = table.Column<Guid>(type: "uuid", nullable: true),
                    DepositAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    Method = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Reference = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    ProviderName = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    ProviderReference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CallbackKey = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    RequestedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RequestedById = table.Column<Guid>(type: "uuid", nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResolvedById = table.Column<Guid>(type: "uuid", nullable: true),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RejectionReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    IsReconciled = table.Column<bool>(type: "boolean", nullable: false),
                    ReconciledAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ReconciledById = table.Column<Guid>(type: "uuid", nullable: true),
                    ReconciliationReference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    CallbackStatus = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    CallbackReceivedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CallbackPayloadHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    RefundedAmount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ReversalIdempotencyKey = table.Column<Guid>(type: "uuid", nullable: true),
                    RefundProcessedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    RefundProcessedById = table.Column<Guid>(type: "uuid", nullable: true),
                    SettlementFundingAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    DepositLiabilityAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    SettlementJournalPostingId = table.Column<Guid>(type: "uuid", nullable: true),
                    RefundReversalJournalPostingId = table.Column<Guid>(type: "uuid", nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payment_transactions", x => x.Id);
                    table.CheckConstraint("CK_payment_transactions_amount", "\"Amount\" > 0");
                    table.ForeignKey(
                        name: "FK_payment_transactions_chart_of_accounts_DepositLiabilityAcco~",
                        columns: x => new { x.DepositLiabilityAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payment_transactions_chart_of_accounts_SettlementFundingAcc~",
                        columns: x => new { x.SettlementFundingAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payment_transactions_customers_CustomerId_OrganizationId",
                        columns: x => new { x.CustomerId, x.OrganizationId },
                        principalTable: "customers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payment_transactions_deposit_accounts_DepositAccountId_Orga~",
                        columns: x => new { x.DepositAccountId, x.OrganizationId },
                        principalTable: "deposit_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payment_transactions_journal_postings_RefundReversalJournal~",
                        columns: x => new { x.RefundReversalJournalPostingId, x.OrganizationId },
                        principalTable: "journal_postings",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payment_transactions_journal_postings_SettlementJournalPost~",
                        columns: x => new { x.SettlementJournalPostingId, x.OrganizationId },
                        principalTable: "journal_postings",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payment_transactions_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "share_purchase_transactions",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    ShareAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    TellerSessionId = table.Column<Guid>(type: "uuid", nullable: false),
                    CashAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    ShareCapitalAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Units = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    UnitValue = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    Status = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Reference = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: false),
                    Notes = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    RecordedById = table.Column<Guid>(type: "uuid", nullable: false),
                    ResolvedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    ResolvedById = table.Column<Guid>(type: "uuid", nullable: true),
                    RejectionReason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    JournalPostingId = table.Column<Guid>(type: "uuid", nullable: true),
                    Revision = table.Column<int>(type: "integer", nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_share_purchase_transactions", x => x.Id);
                    table.UniqueConstraint("AK_share_purchase_transactions_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.CheckConstraint("CK_share_purchase_transactions_amount", "\"Amount\" > 0");
                    table.CheckConstraint("CK_share_purchase_transactions_resolution", "(\"Status\" = 'PendingApproval' AND \"ResolvedAt\" IS NULL AND \"ResolvedById\" IS NULL AND \"JournalPostingId\" IS NULL AND \"RejectionReason\" IS NULL) OR (\"Status\" = 'Posted' AND \"ResolvedAt\" IS NOT NULL AND \"ResolvedById\" IS NOT NULL AND \"JournalPostingId\" IS NOT NULL AND \"RejectionReason\" IS NULL) OR (\"Status\" = 'Rejected' AND \"ResolvedAt\" IS NOT NULL AND \"ResolvedById\" IS NOT NULL AND \"JournalPostingId\" IS NULL AND \"RejectionReason\" IS NOT NULL)");
                    table.CheckConstraint("CK_share_purchase_transactions_units", "\"Units\" > 0");
                    table.ForeignKey(
                        name: "FK_share_purchase_transactions_chart_of_accounts_CashAccountId~",
                        columns: x => new { x.CashAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_share_purchase_transactions_chart_of_accounts_ShareCapitalA~",
                        columns: x => new { x.ShareCapitalAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_share_purchase_transactions_journal_postings_JournalPosting~",
                        columns: x => new { x.JournalPostingId, x.OrganizationId },
                        principalTable: "journal_postings",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_share_purchase_transactions_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_share_purchase_transactions_share_accounts_ShareAccountId_O~",
                        columns: x => new { x.ShareAccountId, x.OrganizationId },
                        principalTable: "share_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_share_purchase_transactions_teller_sessions_TellerSessionId~",
                        columns: x => new { x.TellerSessionId, x.OrganizationId },
                        principalTable: "teller_sessions",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "journal_voucher_lines",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    JournalVoucherId = table.Column<Guid>(type: "uuid", nullable: false),
                    ChartOfAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Side = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    Description = table.Column<string>(type: "character varying(150)", maxLength: 150, nullable: true),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_journal_voucher_lines", x => x.Id);
                    table.UniqueConstraint("AK_journal_voucher_lines_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_journal_voucher_lines_chart_of_accounts_ChartOfAccountId_Or~",
                        columns: x => new { x.ChartOfAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_journal_voucher_lines_journal_vouchers_JournalVoucherId_Org~",
                        columns: x => new { x.JournalVoucherId, x.OrganizationId },
                        principalTable: "journal_vouchers",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_journal_voucher_lines_organizations_OrganizationId",
                        column: x => x.OrganizationId,
                        principalTable: "organizations",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_account_subledger_entries",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationDisbursementRequestId = table.Column<Guid>(type: "uuid", nullable: true),
                    RepaymentInstallmentId = table.Column<Guid>(type: "uuid", nullable: true),
                    RepaymentEntryId = table.Column<Guid>(type: "uuid", nullable: true),
                    IdempotencyKey = table.Column<Guid>(type: "uuid", nullable: false),
                    Type = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    PrincipalDelta = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    InterestDelta = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    ChargesDelta = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    TransactionDate = table.Column<DateOnly>(type: "date", nullable: false),
                    JournalPostingId = table.Column<Guid>(type: "uuid", nullable: false),
                    PostedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    PostedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_account_subledger_entries", x => x.Id);
                    table.UniqueConstraint("AK_loan_account_subledger_entries_Id_OrganizationId", x => new { x.Id, x.OrganizationId });
                    table.ForeignKey(
                        name: "FK_loan_account_subledger_entries_journal_postings_JournalPost~",
                        columns: x => new { x.JournalPostingId, x.OrganizationId },
                        principalTable: "journal_postings",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_account_subledger_entries_loan_accounts_LoanAccountId_~",
                        columns: x => new { x.LoanAccountId, x.OrganizationId },
                        principalTable: "loan_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_account_subledger_entries_loan_application_disbursemen~",
                        columns: x => new { x.LoanApplicationDisbursementRequestId, x.OrganizationId },
                        principalTable: "loan_application_disbursement_requests",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_account_subledger_entries_loan_application_repayment_e~",
                        columns: x => new { x.RepaymentEntryId, x.OrganizationId },
                        principalTable: "loan_application_repayment_entries",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_account_subledger_entries_loan_application_repayment_i~",
                        columns: x => new { x.RepaymentInstallmentId, x.OrganizationId },
                        principalTable: "loan_application_repayment_installments",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "loan_application_disbursement_records",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    LoanApplicationId = table.Column<Guid>(type: "uuid", nullable: false),
                    Amount = table.Column<decimal>(type: "numeric(18,4)", precision: 18, scale: 4, nullable: false),
                    CurrencyCode = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                    DisbursementRequestId = table.Column<Guid>(type: "uuid", nullable: true),
                    Channel = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                    LoanReceivableAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    FundingAccountId = table.Column<Guid>(type: "uuid", nullable: true),
                    TellerSessionId = table.Column<Guid>(type: "uuid", nullable: true),
                    BankTransferReference = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    TransactionDate = table.Column<DateOnly>(type: "date", nullable: true),
                    RecordedByUserId = table.Column<Guid>(type: "uuid", nullable: false),
                    RecordedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    ApprovedByUserId = table.Column<Guid>(type: "uuid", nullable: true),
                    ApprovedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    JournalPostingId = table.Column<Guid>(type: "uuid", nullable: true),
                    Notes = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: false),
                    CreatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    UpdatedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    CreatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    UpdatedById = table.Column<Guid>(type: "uuid", nullable: true),
                    OrganizationId = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_loan_application_disbursement_records", x => x.Id);
                    table.ForeignKey(
                        name: "FK_loan_application_disbursement_records_chart_of_accounts_Fun~",
                        columns: x => new { x.FundingAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_disbursement_records_chart_of_accounts_Loa~",
                        columns: x => new { x.LoanReceivableAccountId, x.OrganizationId },
                        principalTable: "chart_of_accounts",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_disbursement_records_journal_postings_Jour~",
                        columns: x => new { x.JournalPostingId, x.OrganizationId },
                        principalTable: "journal_postings",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_disbursement_records_loan_application_disb~",
                        columns: x => new { x.DisbursementRequestId, x.OrganizationId },
                        principalTable: "loan_application_disbursement_requests",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_disbursement_records_loan_applications_Loa~",
                        columns: x => new { x.LoanApplicationId, x.OrganizationId },
                        principalTable: "loan_applications",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_loan_application_disbursement_records_teller_sessions_Telle~",
                        columns: x => new { x.TellerSessionId, x.OrganizationId },
                        principalTable: "teller_sessions",
                        principalColumns: new[] { "Id", "OrganizationId" },
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_accounting_periods_OrganizationId_Code",
                table: "accounting_periods",
                columns: new[] { "OrganizationId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_accounting_periods_OrganizationId_StartDate_EndDate",
                table: "accounting_periods",
                columns: new[] { "OrganizationId", "StartDate", "EndDate" });

            migrationBuilder.CreateIndex(
                name: "IX_AspNetRoleClaims_RoleId",
                table: "AspNetRoleClaims",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "RoleNameIndex",
                table: "AspNetRoles",
                column: "NormalizedName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserClaims_UserId",
                table: "AspNetUserClaims",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserLogins_UserId",
                table: "AspNetUserLogins",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_AspNetUserRoles_RoleId",
                table: "AspNetUserRoles",
                column: "RoleId");

            migrationBuilder.CreateIndex(
                name: "EmailIndex",
                table: "AspNetUsers",
                column: "NormalizedEmail");

            migrationBuilder.CreateIndex(
                name: "UserNameIndex",
                table: "AspNetUsers",
                column: "NormalizedUserName",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_attendance_records_EmployeeId_OrganizationId",
                table: "attendance_records",
                columns: new[] { "EmployeeId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_attendance_records_OrganizationId_EmployeeId_WorkDate",
                table: "attendance_records",
                columns: new[] { "OrganizationId", "EmployeeId", "WorkDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_audit_events_OrganizationId_ActorUserId_CreatedAt",
                table: "audit_events",
                columns: new[] { "OrganizationId", "ActorUserId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_audit_events_OrganizationId_CreatedAt",
                table: "audit_events",
                columns: new[] { "OrganizationId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_business_days_BranchId_OrganizationId",
                table: "branch_business_days",
                columns: new[] { "BranchId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_branch_business_days_OrganizationId_BranchId",
                table: "branch_business_days",
                columns: new[] { "OrganizationId", "BranchId" },
                unique: true,
                filter: "\"IsClosed\" = FALSE");

            migrationBuilder.CreateIndex(
                name: "IX_branch_business_days_OrganizationId_BranchId_BusinessDate",
                table: "branch_business_days",
                columns: new[] { "OrganizationId", "BranchId", "BusinessDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_branches_CashAccountId_OrganizationId",
                table: "branches",
                columns: new[] { "CashAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_branches_OrganizationId_Code",
                table: "branches",
                columns: new[] { "OrganizationId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_chart_of_accounts_OrganizationId_Code",
                table: "chart_of_accounts",
                columns: new[] { "OrganizationId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_chart_of_accounts_ParentAccountId_OrganizationId",
                table: "chart_of_accounts",
                columns: new[] { "ParentAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_activities_CustomerId_OrganizationId",
                table: "customer_activities",
                columns: new[] { "CustomerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_activities_OrganizationId_CustomerId_CreatedAt",
                table: "customer_activities",
                columns: new[] { "OrganizationId", "CustomerId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_addresses_CustomerId_OrganizationId",
                table: "customer_addresses",
                columns: new[] { "CustomerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_addresses_OrganizationId_CustomerId_AddressType",
                table: "customer_addresses",
                columns: new[] { "OrganizationId", "CustomerId", "AddressType" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_customer_documents_CustomerId_OrganizationId",
                table: "customer_documents",
                columns: new[] { "CustomerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_documents_OrganizationId_CustomerId_CreatedAt",
                table: "customer_documents",
                columns: new[] { "OrganizationId", "CustomerId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_kyc_reviews_CustomerId_OrganizationId",
                table: "customer_kyc_reviews",
                columns: new[] { "CustomerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_kyc_reviews_OrganizationId_CustomerId_ReviewedAt",
                table: "customer_kyc_reviews",
                columns: new[] { "OrganizationId", "CustomerId", "ReviewedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_kyc_reviews_ReviewerUserId",
                table: "customer_kyc_reviews",
                column: "ReviewerUserId");

            migrationBuilder.CreateIndex(
                name: "IX_customer_related_parties_CustomerId_OrganizationId",
                table: "customer_related_parties",
                columns: new[] { "CustomerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_customer_related_parties_OrganizationId_CustomerId_PartyType",
                table: "customer_related_parties",
                columns: new[] { "OrganizationId", "CustomerId", "PartyType" });

            migrationBuilder.CreateIndex(
                name: "IX_customers_BranchId_OrganizationId",
                table: "customers",
                columns: new[] { "BranchId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_customers_OrganizationId_BranchId",
                table: "customers",
                columns: new[] { "OrganizationId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_customers_OrganizationId_NationalId",
                table: "customers",
                columns: new[] { "OrganizationId", "NationalId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_deposit_account_opening_decisions_ApproverUserId",
                table: "deposit_account_opening_decisions",
                column: "ApproverUserId");

            migrationBuilder.CreateIndex(
                name: "UX_deposit_account_opening_decision",
                table: "deposit_account_opening_decisions",
                columns: new[] { "DepositAccountId", "OrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_deposit_accounts_BranchId_OrganizationId",
                table: "deposit_accounts",
                columns: new[] { "BranchId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_accounts_CustomerId_OrganizationId",
                table: "deposit_accounts",
                columns: new[] { "CustomerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_accounts_DepositProductId_OrganizationId",
                table: "deposit_accounts",
                columns: new[] { "DepositProductId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_accounts_DepositProductPolicyVersionId_Organization~",
                table: "deposit_accounts",
                columns: new[] { "DepositProductPolicyVersionId", "OrganizationId", "DepositProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_accounts_OrganizationId_AccountReference",
                table: "deposit_accounts",
                columns: new[] { "OrganizationId", "AccountReference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_deposit_accounts_OrganizationId_BranchId",
                table: "deposit_accounts",
                columns: new[] { "OrganizationId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_accounts_OrganizationId_CustomerId_CreatedAt",
                table: "deposit_accounts",
                columns: new[] { "OrganizationId", "CustomerId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_accounts_OrganizationId_Status_CreatedAt",
                table: "deposit_accounts",
                columns: new[] { "OrganizationId", "Status", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_cash_transactions_CashAccountId_OrganizationId",
                table: "deposit_cash_transactions",
                columns: new[] { "CashAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_cash_transactions_DepositAccountId_OrganizationId",
                table: "deposit_cash_transactions",
                columns: new[] { "DepositAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_cash_transactions_DepositLiabilityAccountId_Organiz~",
                table: "deposit_cash_transactions",
                columns: new[] { "DepositLiabilityAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_cash_transactions_JournalPostingId_OrganizationId",
                table: "deposit_cash_transactions",
                columns: new[] { "JournalPostingId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_cash_transactions_OrganizationId_IdempotencyKey",
                table: "deposit_cash_transactions",
                columns: new[] { "OrganizationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_deposit_cash_transactions_OrganizationId_JournalPostingId",
                table: "deposit_cash_transactions",
                columns: new[] { "OrganizationId", "JournalPostingId" },
                unique: true,
                filter: "\"JournalPostingId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_deposit_cash_transactions_OrganizationId_Reference",
                table: "deposit_cash_transactions",
                columns: new[] { "OrganizationId", "Reference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_deposit_cash_transactions_OrganizationId_TellerSessionId_St~",
                table: "deposit_cash_transactions",
                columns: new[] { "OrganizationId", "TellerSessionId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_cash_transactions_TellerSessionId_OrganizationId",
                table: "deposit_cash_transactions",
                columns: new[] { "TellerSessionId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_product_policy_versions_DepositProductId_Organizati~",
                table: "deposit_product_policy_versions",
                columns: new[] { "DepositProductId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_product_policy_versions_OrganizationId_DepositProd~1",
                table: "deposit_product_policy_versions",
                columns: new[] { "OrganizationId", "DepositProductId", "EffectiveFrom" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_deposit_product_policy_versions_OrganizationId_DepositProdu~",
                table: "deposit_product_policy_versions",
                columns: new[] { "OrganizationId", "DepositProductId" },
                unique: true,
                filter: "\"EffectiveTo\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_deposit_products_DepositLiabilityAccountId_OrganizationId",
                table: "deposit_products",
                columns: new[] { "DepositLiabilityAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_deposit_products_OrganizationId_Code",
                table: "deposit_products",
                columns: new[] { "OrganizationId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeLeaveRequests_EmployeeId",
                table: "EmployeeLeaveRequests",
                column: "EmployeeId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeLeaveRequests_LeaveTypeId",
                table: "EmployeeLeaveRequests",
                column: "LeaveTypeId");

            migrationBuilder.CreateIndex(
                name: "IX_EmployeeLeaveRequestYearAllocations_LeaveRequestId_LeaveYear",
                table: "EmployeeLeaveRequestYearAllocations",
                columns: new[] { "LeaveRequestId", "LeaveYear" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_employees_BranchId_OrganizationId",
                table: "employees",
                columns: new[] { "BranchId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_employees_OrganizationId_BranchId",
                table: "employees",
                columns: new[] { "OrganizationId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_employees_OrganizationId_EmployeeNumber",
                table: "employees",
                columns: new[] { "OrganizationId", "EmployeeNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_fixed_asset_depreciation_runs_FixedAssetId_OrganizationId",
                table: "fixed_asset_depreciation_runs",
                columns: new[] { "FixedAssetId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_fixed_asset_depreciation_runs_OrganizationId_FixedAssetId_D~",
                table: "fixed_asset_depreciation_runs",
                columns: new[] { "OrganizationId", "FixedAssetId", "DepreciationDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_fixed_asset_depreciation_runs_OrganizationId_IdempotencyKey",
                table: "fixed_asset_depreciation_runs",
                columns: new[] { "OrganizationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_fixed_assets_OrganizationId_Code",
                table: "fixed_assets",
                columns: new[] { "OrganizationId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inventory_items_OrganizationId_Code",
                table: "inventory_items",
                columns: new[] { "OrganizationId", "Code" },
                unique: true);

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
                name: "IX_inventory_stock_movements_PurchaseOrderLineId_OrganizationId",
                table: "inventory_stock_movements",
                columns: new[] { "PurchaseOrderLineId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_stock_movements_SourceLocationId_OrganizationId",
                table: "inventory_stock_movements",
                columns: new[] { "SourceLocationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_stock_movements_SupplierId_OrganizationId",
                table: "inventory_stock_movements",
                columns: new[] { "SupplierId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_valuation_lots_InventoryItemId_OrganizationId",
                table: "inventory_valuation_lots",
                columns: new[] { "InventoryItemId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_valuation_lots_OrganizationId_InventoryItemId_Sto~",
                table: "inventory_valuation_lots",
                columns: new[] { "OrganizationId", "InventoryItemId", "StockLocationId", "ReceivedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_valuation_lots_OrganizationId_SourceMovementId",
                table: "inventory_valuation_lots",
                columns: new[] { "OrganizationId", "SourceMovementId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_inventory_valuation_lots_PurchaseOrderLineId_OrganizationId",
                table: "inventory_valuation_lots",
                columns: new[] { "PurchaseOrderLineId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_valuation_lots_SourceMovementId_OrganizationId",
                table: "inventory_valuation_lots",
                columns: new[] { "SourceMovementId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_inventory_valuation_lots_StockLocationId_OrganizationId",
                table: "inventory_valuation_lots",
                columns: new[] { "StockLocationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_ledger_entries_BranchId_OrganizationId",
                table: "journal_ledger_entries",
                columns: new[] { "BranchId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_ledger_entries_ChartOfAccountId_OrganizationId",
                table: "journal_ledger_entries",
                columns: new[] { "ChartOfAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_ledger_entries_JournalPostingId_OrganizationId",
                table: "journal_ledger_entries",
                columns: new[] { "JournalPostingId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_ledger_entries_JournalVoucherLineId_OrganizationId",
                table: "journal_ledger_entries",
                columns: new[] { "JournalVoucherLineId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_ledger_entries_OrganizationId_BranchId",
                table: "journal_ledger_entries",
                columns: new[] { "OrganizationId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_ledger_entries_OrganizationId_ChartOfAccountId",
                table: "journal_ledger_entries",
                columns: new[] { "OrganizationId", "ChartOfAccountId" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_ledger_entries_OrganizationId_JournalVoucherLineId",
                table: "journal_ledger_entries",
                columns: new[] { "OrganizationId", "JournalVoucherLineId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_journal_postings_BranchId_OrganizationId",
                table: "journal_postings",
                columns: new[] { "BranchId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_postings_JournalVoucherId_OrganizationId",
                table: "journal_postings",
                columns: new[] { "JournalVoucherId", "OrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_journal_postings_OrganizationId_BranchId",
                table: "journal_postings",
                columns: new[] { "OrganizationId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_postings_OrganizationId_IdempotencyKey",
                table: "journal_postings",
                columns: new[] { "OrganizationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_journal_postings_OrganizationId_JournalVoucherId",
                table: "journal_postings",
                columns: new[] { "OrganizationId", "JournalVoucherId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_journal_postings_OrganizationId_PostingDate",
                table: "journal_postings",
                columns: new[] { "OrganizationId", "PostingDate" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_voucher_lines_ChartOfAccountId_OrganizationId",
                table: "journal_voucher_lines",
                columns: new[] { "ChartOfAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_voucher_lines_JournalVoucherId_OrganizationId",
                table: "journal_voucher_lines",
                columns: new[] { "JournalVoucherId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_voucher_lines_OrganizationId",
                table: "journal_voucher_lines",
                column: "OrganizationId");

            migrationBuilder.CreateIndex(
                name: "IX_journal_vouchers_BranchId_OrganizationId",
                table: "journal_vouchers",
                columns: new[] { "BranchId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_vouchers_OrganizationId_BranchId",
                table: "journal_vouchers",
                columns: new[] { "OrganizationId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_vouchers_OrganizationId_ReversalOfPostingId",
                table: "journal_vouchers",
                columns: new[] { "OrganizationId", "ReversalOfPostingId" },
                unique: true,
                filter: "\"ReversalOfPostingId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_journal_vouchers_OrganizationId_TransactionDate",
                table: "journal_vouchers",
                columns: new[] { "OrganizationId", "TransactionDate" });

            migrationBuilder.CreateIndex(
                name: "IX_journal_vouchers_ReversalOfPostingId_OrganizationId",
                table: "journal_vouchers",
                columns: new[] { "ReversalOfPostingId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_LeaveCalendarHolidays_OrganizationId_Date",
                table: "LeaveCalendarHolidays",
                columns: new[] { "OrganizationId", "Date" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_LeaveTypes_OrganizationId_Code",
                table: "LeaveTypes",
                columns: new[] { "OrganizationId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_lifecycle_actions_LoanAccountId_OrganizationId",
                table: "loan_account_lifecycle_actions",
                columns: new[] { "LoanAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_lifecycle_actions_LoanApplicationId_Organizati~",
                table: "loan_account_lifecycle_actions",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_lifecycle_actions_OrganizationId_LoanAccountId~",
                table: "loan_account_lifecycle_actions",
                columns: new[] { "OrganizationId", "LoanAccountId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_lifecycle_actions_OrganizationId_LoanApplicati~",
                table: "loan_account_lifecycle_actions",
                columns: new[] { "OrganizationId", "LoanApplicationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_JournalPostingId_Organizatio~",
                table: "loan_account_subledger_entries",
                columns: new[] { "JournalPostingId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_LoanAccountId_OrganizationId",
                table: "loan_account_subledger_entries",
                columns: new[] { "LoanAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_LoanApplicationDisbursementR~",
                table: "loan_account_subledger_entries",
                columns: new[] { "LoanApplicationDisbursementRequestId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_OrganizationId_IdempotencyKey",
                table: "loan_account_subledger_entries",
                columns: new[] { "OrganizationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_OrganizationId_JournalPostin~",
                table: "loan_account_subledger_entries",
                columns: new[] { "OrganizationId", "JournalPostingId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_OrganizationId_LoanApplicati~",
                table: "loan_account_subledger_entries",
                columns: new[] { "OrganizationId", "LoanApplicationDisbursementRequestId" },
                unique: true,
                filter: "\"LoanApplicationDisbursementRequestId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_OrganizationId_RepaymentEntr~",
                table: "loan_account_subledger_entries",
                columns: new[] { "OrganizationId", "RepaymentEntryId", "Type" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_OrganizationId_RepaymentInst~",
                table: "loan_account_subledger_entries",
                columns: new[] { "OrganizationId", "RepaymentInstallmentId" },
                unique: true,
                filter: "\"RepaymentInstallmentId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_RepaymentEntryId_Organizatio~",
                table: "loan_account_subledger_entries",
                columns: new[] { "RepaymentEntryId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_account_subledger_entries_RepaymentInstallmentId_Organ~",
                table: "loan_account_subledger_entries",
                columns: new[] { "RepaymentInstallmentId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_BranchId_OrganizationId",
                table: "loan_accounts",
                columns: new[] { "BranchId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_CustomerId_OrganizationId",
                table: "loan_accounts",
                columns: new[] { "CustomerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_InterestIncomeAccountId_OrganizationId",
                table: "loan_accounts",
                columns: new[] { "InterestIncomeAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_LateFeeIncomeAccountId_OrganizationId",
                table: "loan_accounts",
                columns: new[] { "LateFeeIncomeAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_LoanApplicationId_OrganizationId",
                table: "loan_accounts",
                columns: new[] { "LoanApplicationId", "OrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_LoanProductId_OrganizationId",
                table: "loan_accounts",
                columns: new[] { "LoanProductId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_LoanProductPolicyVersionId_OrganizationId_Loa~",
                table: "loan_accounts",
                columns: new[] { "LoanProductPolicyVersionId", "OrganizationId", "LoanProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_LoanReceivableAccountId_OrganizationId",
                table: "loan_accounts",
                columns: new[] { "LoanReceivableAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_OrganizationId_AccountReference",
                table: "loan_accounts",
                columns: new[] { "OrganizationId", "AccountReference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_OrganizationId_CustomerId_OpenedAt",
                table: "loan_accounts",
                columns: new[] { "OrganizationId", "CustomerId", "OpenedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_OrganizationId_LoanApplicationId",
                table: "loan_accounts",
                columns: new[] { "OrganizationId", "LoanApplicationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_ProcessingFeeIncomeAccountId_OrganizationId",
                table: "loan_accounts",
                columns: new[] { "ProcessingFeeIncomeAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_accounts_WriteOffExpenseAccountId_OrganizationId",
                table: "loan_accounts",
                columns: new[] { "WriteOffExpenseAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_approvals_LoanApplicationId_OrganizationId",
                table: "loan_application_approvals",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_approvals_OrganizationId_LoanApplicationId~",
                table: "loan_application_approvals",
                columns: new[] { "OrganizationId", "LoanApplicationId", "DecidedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_collateral_DepositAccountId_OrganizationId",
                table: "loan_application_collateral",
                columns: new[] { "DepositAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_collateral_LoanApplicationId_OrganizationId",
                table: "loan_application_collateral",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_collateral_OrganizationId_DepositAccountId~",
                table: "loan_application_collateral",
                columns: new[] { "OrganizationId", "DepositAccountId", "ReleasedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_collateral_OrganizationId_LoanApplicationI~",
                table: "loan_application_collateral",
                columns: new[] { "OrganizationId", "LoanApplicationId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_collateral_OrganizationId_ShareAccountId_R~",
                table: "loan_application_collateral",
                columns: new[] { "OrganizationId", "ShareAccountId", "ReleasedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_collateral_OwnerCustomerId_OrganizationId",
                table: "loan_application_collateral",
                columns: new[] { "OwnerCustomerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_collateral_ShareAccountId_OrganizationId",
                table: "loan_application_collateral",
                columns: new[] { "ShareAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_records_DisbursementRequestId~",
                table: "loan_application_disbursement_records",
                columns: new[] { "DisbursementRequestId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_records_FundingAccountId_Orga~",
                table: "loan_application_disbursement_records",
                columns: new[] { "FundingAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_records_JournalPostingId_Orga~",
                table: "loan_application_disbursement_records",
                columns: new[] { "JournalPostingId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_records_LoanApplicationId_Org~",
                table: "loan_application_disbursement_records",
                columns: new[] { "LoanApplicationId", "OrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_records_LoanReceivableAccount~",
                table: "loan_application_disbursement_records",
                columns: new[] { "LoanReceivableAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_records_OrganizationId_Disbur~",
                table: "loan_application_disbursement_records",
                columns: new[] { "OrganizationId", "DisbursementRequestId" },
                unique: true,
                filter: "\"DisbursementRequestId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_records_TellerSessionId_Organ~",
                table: "loan_application_disbursement_records",
                columns: new[] { "TellerSessionId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_requests_FundingAccountId_Org~",
                table: "loan_application_disbursement_requests",
                columns: new[] { "FundingAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_requests_JournalPostingId_Org~",
                table: "loan_application_disbursement_requests",
                columns: new[] { "JournalPostingId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_requests_LoanApplicationId_Or~",
                table: "loan_application_disbursement_requests",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_requests_LoanReceivableAccoun~",
                table: "loan_application_disbursement_requests",
                columns: new[] { "LoanReceivableAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_requests_OrganizationId_Idemp~",
                table: "loan_application_disbursement_requests",
                columns: new[] { "OrganizationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_requests_OrganizationId_Journ~",
                table: "loan_application_disbursement_requests",
                columns: new[] { "OrganizationId", "JournalPostingId" },
                unique: true,
                filter: "\"JournalPostingId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_requests_OrganizationId_LoanA~",
                table: "loan_application_disbursement_requests",
                columns: new[] { "OrganizationId", "LoanApplicationId" },
                unique: true,
                filter: "\"Status\" = 'Pending'");

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_disbursement_requests_TellerSessionId_Orga~",
                table: "loan_application_disbursement_requests",
                columns: new[] { "TellerSessionId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_guarantors_GuarantorCustomerId_Organizatio~",
                table: "loan_application_guarantors",
                columns: new[] { "GuarantorCustomerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_guarantors_LoanApplicationId_OrganizationId",
                table: "loan_application_guarantors",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_guarantors_OrganizationId_LoanApplicationI~",
                table: "loan_application_guarantors",
                columns: new[] { "OrganizationId", "LoanApplicationId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_entries_InstallmentId_Organizati~",
                table: "loan_application_repayment_entries",
                columns: new[] { "InstallmentId", "OrganizationId", "PaymentDate" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_entries_LoanApplicationId_Organi~",
                table: "loan_application_repayment_entries",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_entries_OrganizationId_LoanAppli~",
                table: "loan_application_repayment_entries",
                columns: new[] { "OrganizationId", "LoanApplicationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_installments_OrganizationId_DueD~",
                table: "loan_application_repayment_installments",
                columns: new[] { "OrganizationId", "DueDate" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_installments_RepaymentScheduleId~",
                table: "loan_application_repayment_installments",
                columns: new[] { "RepaymentScheduleId", "OrganizationId", "InstallmentNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_receipt_confirmations_Organizati~",
                table: "loan_application_repayment_receipt_confirmations",
                columns: new[] { "OrganizationId", "ConfirmedByUserId", "ConfirmedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_receipt_confirmations_RepaymentE~",
                table: "loan_application_repayment_receipt_confirmations",
                columns: new[] { "RepaymentEntryId", "OrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_reversals_LoanApplicationId_Orga~",
                table: "loan_application_repayment_reversals",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_reversals_OrganizationId_LoanApp~",
                table: "loan_application_repayment_reversals",
                columns: new[] { "OrganizationId", "LoanApplicationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_reversals_OrganizationId_Repayme~",
                table: "loan_application_repayment_reversals",
                columns: new[] { "OrganizationId", "RepaymentEntryId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_reversals_RepaymentEntryId_Organ~",
                table: "loan_application_repayment_reversals",
                columns: new[] { "RepaymentEntryId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_repayment_schedules_LoanApplicationId_Orga~",
                table: "loan_application_repayment_schedules",
                columns: new[] { "LoanApplicationId", "OrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_restructuring_assessments_OrganizationId_A~",
                table: "loan_application_restructuring_assessments",
                columns: new[] { "OrganizationId", "AssessedByUserId", "AssessedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_restructuring_assessments_RestructuringReq~",
                table: "loan_application_restructuring_assessments",
                columns: new[] { "RestructuringRequestId", "OrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_restructuring_requests_LoanApplicationId_O~",
                table: "loan_application_restructuring_requests",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_restructuring_requests_OrganizationId_Loa~1",
                table: "loan_application_restructuring_requests",
                columns: new[] { "OrganizationId", "LoanApplicationId", "RequestedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_restructuring_requests_OrganizationId_Loan~",
                table: "loan_application_restructuring_requests",
                columns: new[] { "OrganizationId", "LoanApplicationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_application_sanctions_LoanApplicationId_OrganizationId",
                table: "loan_application_sanctions",
                columns: new[] { "LoanApplicationId", "OrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_applications_BranchId_OrganizationId",
                table: "loan_applications",
                columns: new[] { "BranchId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_applications_CustomerId_OrganizationId",
                table: "loan_applications",
                columns: new[] { "CustomerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_applications_LoanProductId_OrganizationId",
                table: "loan_applications",
                columns: new[] { "LoanProductId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_applications_LoanProductPolicyVersionId_OrganizationId~",
                table: "loan_applications",
                columns: new[] { "LoanProductPolicyVersionId", "OrganizationId", "LoanProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_applications_OrganizationId_ApplicationNumber",
                table: "loan_applications",
                columns: new[] { "OrganizationId", "ApplicationNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_applications_OrganizationId_BranchId",
                table: "loan_applications",
                columns: new[] { "OrganizationId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_arrears_snapshots_LoanAccountId_OrganizationId",
                table: "loan_arrears_snapshots",
                columns: new[] { "LoanAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_arrears_snapshots_LoanApplicationId_OrganizationId",
                table: "loan_arrears_snapshots",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_arrears_snapshots_OrganizationId_LoanAccountId_Snapsho~",
                table: "loan_arrears_snapshots",
                columns: new[] { "OrganizationId", "LoanAccountId", "SnapshotDate" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_arrears_snapshots_OrganizationId_SnapshotDate_ArrearsB~",
                table: "loan_arrears_snapshots",
                columns: new[] { "OrganizationId", "SnapshotDate", "ArrearsBucket" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_charge_reversals_LoanAccountId_OrganizationId",
                table: "loan_charge_reversals",
                columns: new[] { "LoanAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_charge_reversals_LoanApplicationId_OrganizationId",
                table: "loan_charge_reversals",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_charge_reversals_OrganizationId_LoanApplicationId_Idem~",
                table: "loan_charge_reversals",
                columns: new[] { "OrganizationId", "LoanApplicationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_charge_reversals_RepaymentInstallmentId_OrganizationId",
                table: "loan_charge_reversals",
                columns: new[] { "RepaymentInstallmentId", "OrganizationId" });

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

            migrationBuilder.CreateIndex(
                name: "IX_loan_eligibility_assessments_LoanApplicationId_Organization~",
                table: "loan_eligibility_assessments",
                columns: new[] { "LoanApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_eligibility_assessments_OrganizationId_LoanApplication~",
                table: "loan_eligibility_assessments",
                columns: new[] { "OrganizationId", "LoanApplicationId", "AssessedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_product_policy_versions_LoanProductId_OrganizationId",
                table: "loan_product_policy_versions",
                columns: new[] { "LoanProductId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_product_policy_versions_OrganizationId_LoanProductId",
                table: "loan_product_policy_versions",
                columns: new[] { "OrganizationId", "LoanProductId" },
                unique: true,
                filter: "\"EffectiveTo\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_loan_product_policy_versions_OrganizationId_LoanProductId_E~",
                table: "loan_product_policy_versions",
                columns: new[] { "OrganizationId", "LoanProductId", "EffectiveFrom" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_products_InterestIncomeAccountId_OrganizationId",
                table: "loan_products",
                columns: new[] { "InterestIncomeAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_products_LateFeeIncomeAccountId_OrganizationId",
                table: "loan_products",
                columns: new[] { "LateFeeIncomeAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_products_LoanReceivableAccountId_OrganizationId",
                table: "loan_products",
                columns: new[] { "LoanReceivableAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_products_OrganizationId_Code",
                table: "loan_products",
                columns: new[] { "OrganizationId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_loan_products_ProcessingFeeIncomeAccountId_OrganizationId",
                table: "loan_products",
                columns: new[] { "ProcessingFeeIncomeAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_loan_products_WriteOffExpenseAccountId_OrganizationId",
                table: "loan_products",
                columns: new[] { "WriteOffExpenseAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_member_portal_accounts_CustomerId_OrganizationId",
                table: "member_portal_accounts",
                columns: new[] { "CustomerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_member_portal_accounts_MemberId_OrganizationId",
                table: "member_portal_accounts",
                columns: new[] { "MemberId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_member_portal_accounts_OrganizationId_CustomerId",
                table: "member_portal_accounts",
                columns: new[] { "OrganizationId", "CustomerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_member_portal_accounts_OrganizationId_MemberId",
                table: "member_portal_accounts",
                columns: new[] { "OrganizationId", "MemberId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_member_portal_accounts_OrganizationId_UserId",
                table: "member_portal_accounts",
                columns: new[] { "OrganizationId", "UserId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_members_CustomerId_OrganizationId",
                table: "members",
                columns: new[] { "CustomerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_members_OrganizationId_CustomerId",
                table: "members",
                columns: new[] { "OrganizationId", "CustomerId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_members_OrganizationId_MemberNumber",
                table: "members",
                columns: new[] { "OrganizationId", "MemberNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_membership_applications_CustomerId_OrganizationId",
                table: "membership_applications",
                columns: new[] { "CustomerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_membership_applications_OrganizationId_ApplicationNumber",
                table: "membership_applications",
                columns: new[] { "OrganizationId", "ApplicationNumber" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_notification_delivery_attempts_NotificationMessageId_Organi~",
                table: "notification_delivery_attempts",
                columns: new[] { "NotificationMessageId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_notification_delivery_attempts_OrganizationId_NotificationM~",
                table: "notification_delivery_attempts",
                columns: new[] { "OrganizationId", "NotificationMessageId", "AttemptNumber" });

            migrationBuilder.CreateIndex(
                name: "IX_notification_messages_OrganizationId_IdempotencyKey",
                table: "notification_messages",
                columns: new[] { "OrganizationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_notification_messages_OrganizationId_Status_NextAttemptAt",
                table: "notification_messages",
                columns: new[] { "OrganizationId", "Status", "NextAttemptAt" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_invitations_BranchId_OrganizationId",
                table: "organization_invitations",
                columns: new[] { "BranchId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_invitations_OrganizationId_NormalizedEmail_Exp~",
                table: "organization_invitations",
                columns: new[] { "OrganizationId", "NormalizedEmail", "ExpiresAt" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_invitations_RoleId_OrganizationId",
                table: "organization_invitations",
                columns: new[] { "RoleId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_invitations_TokenHash",
                table: "organization_invitations",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organization_role_permissions_RoleId_OrganizationId",
                table: "organization_role_permissions",
                columns: new[] { "RoleId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_roles_OrganizationId_Code",
                table: "organization_roles",
                columns: new[] { "OrganizationId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organization_user_assignment_roles_RoleId_OrganizationId",
                table: "organization_user_assignment_roles",
                columns: new[] { "RoleId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_user_assignments_BranchId_OrganizationId",
                table: "organization_user_assignments",
                columns: new[] { "BranchId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_user_assignments_OrganizationId_RoleId",
                table: "organization_user_assignments",
                columns: new[] { "OrganizationId", "RoleId" });

            migrationBuilder.CreateIndex(
                name: "IX_organization_user_assignments_RoleId_OrganizationId",
                table: "organization_user_assignments",
                columns: new[] { "RoleId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_OrganizationLeaveCalendars_OrganizationId",
                table: "OrganizationLeaveCalendars",
                column: "OrganizationId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_organizations_Code",
                table: "organizations",
                column: "Code",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payment_transactions_CustomerId_OrganizationId",
                table: "payment_transactions",
                columns: new[] { "CustomerId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_payment_transactions_DepositAccountId_OrganizationId",
                table: "payment_transactions",
                columns: new[] { "DepositAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_payment_transactions_DepositLiabilityAccountId_Organization~",
                table: "payment_transactions",
                columns: new[] { "DepositLiabilityAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_payment_transactions_OrganizationId_IdempotencyKey",
                table: "payment_transactions",
                columns: new[] { "OrganizationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payment_transactions_OrganizationId_ProviderReference",
                table: "payment_transactions",
                columns: new[] { "OrganizationId", "ProviderReference" },
                unique: true,
                filter: "\"ProviderReference\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_payment_transactions_OrganizationId_Reference",
                table: "payment_transactions",
                columns: new[] { "OrganizationId", "Reference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payment_transactions_OrganizationId_Status",
                table: "payment_transactions",
                columns: new[] { "OrganizationId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_payment_transactions_RefundReversalJournalPostingId_Organiz~",
                table: "payment_transactions",
                columns: new[] { "RefundReversalJournalPostingId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_payment_transactions_SettlementFundingAccountId_Organizatio~",
                table: "payment_transactions",
                columns: new[] { "SettlementFundingAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_payment_transactions_SettlementJournalPostingId_Organizatio~",
                table: "payment_transactions",
                columns: new[] { "SettlementJournalPostingId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_payroll_run_salary_lines_OrganizationId_PayrollRunId_Employ~",
                table: "payroll_run_salary_lines",
                columns: new[] { "OrganizationId", "PayrollRunId", "EmployeeId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payroll_run_salary_lines_PayrollRunId_OrganizationId",
                table: "payroll_run_salary_lines",
                columns: new[] { "PayrollRunId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_payroll_runs_BranchId_OrganizationId",
                table: "payroll_runs",
                columns: new[] { "BranchId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_payroll_runs_OrganizationId_BranchId",
                table: "payroll_runs",
                columns: new[] { "OrganizationId", "BranchId" });

            migrationBuilder.CreateIndex(
                name: "IX_payroll_runs_OrganizationId_IdempotencyKey",
                table: "payroll_runs",
                columns: new[] { "OrganizationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_payroll_runs_OrganizationId_Reference",
                table: "payroll_runs",
                columns: new[] { "OrganizationId", "Reference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_TokenHash",
                table: "refresh_tokens",
                column: "TokenHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_refresh_tokens_UserId_FamilyId_RevokedAt",
                table: "refresh_tokens",
                columns: new[] { "UserId", "FamilyId", "RevokedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_salary_structures_EmployeeId_OrganizationId",
                table: "salary_structures",
                columns: new[] { "EmployeeId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_salary_structures_OrganizationId_EmployeeId_EffectiveFrom",
                table: "salary_structures",
                columns: new[] { "OrganizationId", "EmployeeId", "EffectiveFrom" });

            migrationBuilder.CreateIndex(
                name: "IX_share_accounts_MemberId_OrganizationId",
                table: "share_accounts",
                columns: new[] { "MemberId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_share_accounts_OrganizationId_AccountReference",
                table: "share_accounts",
                columns: new[] { "OrganizationId", "AccountReference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_share_accounts_OrganizationId_MemberId_ShareProductId",
                table: "share_accounts",
                columns: new[] { "OrganizationId", "MemberId", "ShareProductId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_share_accounts_ShareProductId_OrganizationId",
                table: "share_accounts",
                columns: new[] { "ShareProductId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_share_product_policy_versions_OrganizationId_ShareProductId",
                table: "share_product_policy_versions",
                columns: new[] { "OrganizationId", "ShareProductId" },
                unique: true,
                filter: "\"EffectiveTo\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_share_product_policy_versions_OrganizationId_ShareProductId~",
                table: "share_product_policy_versions",
                columns: new[] { "OrganizationId", "ShareProductId", "EffectiveFrom" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_share_product_policy_versions_ShareProductId_OrganizationId",
                table: "share_product_policy_versions",
                columns: new[] { "ShareProductId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_share_products_OrganizationId_Code",
                table: "share_products",
                columns: new[] { "OrganizationId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_share_purchase_transactions_CashAccountId_OrganizationId",
                table: "share_purchase_transactions",
                columns: new[] { "CashAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_share_purchase_transactions_JournalPostingId_OrganizationId",
                table: "share_purchase_transactions",
                columns: new[] { "JournalPostingId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_share_purchase_transactions_OrganizationId_IdempotencyKey",
                table: "share_purchase_transactions",
                columns: new[] { "OrganizationId", "IdempotencyKey" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_share_purchase_transactions_OrganizationId_JournalPostingId",
                table: "share_purchase_transactions",
                columns: new[] { "OrganizationId", "JournalPostingId" },
                unique: true,
                filter: "\"JournalPostingId\" IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_share_purchase_transactions_OrganizationId_Reference",
                table: "share_purchase_transactions",
                columns: new[] { "OrganizationId", "Reference" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_share_purchase_transactions_OrganizationId_TellerSessionId_~",
                table: "share_purchase_transactions",
                columns: new[] { "OrganizationId", "TellerSessionId", "Status" });

            migrationBuilder.CreateIndex(
                name: "IX_share_purchase_transactions_ShareAccountId_OrganizationId",
                table: "share_purchase_transactions",
                columns: new[] { "ShareAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_share_purchase_transactions_ShareCapitalAccountId_Organizat~",
                table: "share_purchase_transactions",
                columns: new[] { "ShareCapitalAccountId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_share_purchase_transactions_TellerSessionId_OrganizationId",
                table: "share_purchase_transactions",
                columns: new[] { "TellerSessionId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_share_subscription_decision_records_ShareSubscriptionId_Org~",
                table: "share_subscription_decision_records",
                columns: new[] { "ShareSubscriptionId", "OrganizationId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_share_subscriptions_MembershipApplicationId_OrganizationId",
                table: "share_subscriptions",
                columns: new[] { "MembershipApplicationId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_share_subscriptions_OrganizationId_MembershipApplicationId_~",
                table: "share_subscriptions",
                columns: new[] { "OrganizationId", "MembershipApplicationId", "CreatedAt" });

            migrationBuilder.CreateIndex(
                name: "IX_share_subscriptions_ShareProductId_OrganizationId",
                table: "share_subscriptions",
                columns: new[] { "ShareProductId", "OrganizationId" });

            migrationBuilder.CreateIndex(
                name: "IX_share_subscriptions_ShareProductPolicyVersionId_Organizatio~",
                table: "share_subscriptions",
                columns: new[] { "ShareProductPolicyVersionId", "OrganizationId", "ShareProductId" });

            migrationBuilder.CreateIndex(
                name: "IX_stock_locations_OrganizationId_Code",
                table: "stock_locations",
                columns: new[] { "OrganizationId", "Code" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_suppliers_OrganizationId_Code",
                table: "suppliers",
                columns: new[] { "OrganizationId", "Code" },
                unique: true);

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

            migrationBuilder.AddForeignKey(
                name: "FK_deposit_cash_transactions_journal_postings_JournalPostingId~",
                table: "deposit_cash_transactions",
                columns: new[] { "JournalPostingId", "OrganizationId" },
                principalTable: "journal_postings",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_journal_ledger_entries_journal_postings_JournalPostingId_Or~",
                table: "journal_ledger_entries",
                columns: new[] { "JournalPostingId", "OrganizationId" },
                principalTable: "journal_postings",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_journal_ledger_entries_journal_voucher_lines_JournalVoucher~",
                table: "journal_ledger_entries",
                columns: new[] { "JournalVoucherLineId", "OrganizationId" },
                principalTable: "journal_voucher_lines",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_journal_postings_journal_vouchers_JournalVoucherId_Organiza~",
                table: "journal_postings",
                columns: new[] { "JournalVoucherId", "OrganizationId" },
                principalTable: "journal_vouchers",
                principalColumns: new[] { "Id", "OrganizationId" },
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_branches_organizations_OrganizationId",
                table: "branches");

            migrationBuilder.DropForeignKey(
                name: "FK_chart_of_accounts_organizations_OrganizationId",
                table: "chart_of_accounts");

            migrationBuilder.DropForeignKey(
                name: "FK_journal_postings_organizations_OrganizationId",
                table: "journal_postings");

            migrationBuilder.DropForeignKey(
                name: "FK_journal_vouchers_organizations_OrganizationId",
                table: "journal_vouchers");

            migrationBuilder.DropForeignKey(
                name: "FK_journal_postings_branches_BranchId_OrganizationId",
                table: "journal_postings");

            migrationBuilder.DropForeignKey(
                name: "FK_journal_vouchers_branches_BranchId_OrganizationId",
                table: "journal_vouchers");

            migrationBuilder.DropForeignKey(
                name: "FK_journal_vouchers_journal_postings_ReversalOfPostingId_Organ~",
                table: "journal_vouchers");

            migrationBuilder.DropTable(
                name: "accounting_periods");

            migrationBuilder.DropTable(
                name: "AspNetRoleClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserClaims");

            migrationBuilder.DropTable(
                name: "AspNetUserLogins");

            migrationBuilder.DropTable(
                name: "AspNetUserRoles");

            migrationBuilder.DropTable(
                name: "AspNetUserTokens");

            migrationBuilder.DropTable(
                name: "attendance_records");

            migrationBuilder.DropTable(
                name: "audit_events");

            migrationBuilder.DropTable(
                name: "customer_activities");

            migrationBuilder.DropTable(
                name: "customer_addresses");

            migrationBuilder.DropTable(
                name: "customer_documents");

            migrationBuilder.DropTable(
                name: "customer_kyc_reviews");

            migrationBuilder.DropTable(
                name: "customer_related_parties");

            migrationBuilder.DropTable(
                name: "deposit_account_opening_decisions");

            migrationBuilder.DropTable(
                name: "deposit_cash_transactions");

            migrationBuilder.DropTable(
                name: "EmployeeLeaveRequestYearAllocations");

            migrationBuilder.DropTable(
                name: "fixed_asset_depreciation_runs");

            migrationBuilder.DropTable(
                name: "inventory_valuation_lots");

            migrationBuilder.DropTable(
                name: "journal_ledger_entries");

            migrationBuilder.DropTable(
                name: "LeaveCalendarHolidays");

            migrationBuilder.DropTable(
                name: "loan_account_lifecycle_actions");

            migrationBuilder.DropTable(
                name: "loan_account_subledger_entries");

            migrationBuilder.DropTable(
                name: "loan_application_approvals");

            migrationBuilder.DropTable(
                name: "loan_application_collateral");

            migrationBuilder.DropTable(
                name: "loan_application_disbursement_records");

            migrationBuilder.DropTable(
                name: "loan_application_guarantors");

            migrationBuilder.DropTable(
                name: "loan_application_repayment_receipt_confirmations");

            migrationBuilder.DropTable(
                name: "loan_application_repayment_reversals");

            migrationBuilder.DropTable(
                name: "loan_application_restructuring_assessments");

            migrationBuilder.DropTable(
                name: "loan_application_sanctions");

            migrationBuilder.DropTable(
                name: "loan_arrears_snapshots");

            migrationBuilder.DropTable(
                name: "loan_charge_reversals");

            migrationBuilder.DropTable(
                name: "loan_due_date_automation_jobs");

            migrationBuilder.DropTable(
                name: "loan_eligibility_assessments");

            migrationBuilder.DropTable(
                name: "member_portal_accounts");

            migrationBuilder.DropTable(
                name: "MfaEmailOtpChallenges");

            migrationBuilder.DropTable(
                name: "notification_delivery_attempts");

            migrationBuilder.DropTable(
                name: "organization_invitations");

            migrationBuilder.DropTable(
                name: "organization_role_permissions");

            migrationBuilder.DropTable(
                name: "organization_user_assignment_roles");

            migrationBuilder.DropTable(
                name: "OrganizationLeaveCalendars");

            migrationBuilder.DropTable(
                name: "payment_transactions");

            migrationBuilder.DropTable(
                name: "payroll_run_salary_lines");

            migrationBuilder.DropTable(
                name: "refresh_tokens");

            migrationBuilder.DropTable(
                name: "salary_structures");

            migrationBuilder.DropTable(
                name: "share_purchase_transactions");

            migrationBuilder.DropTable(
                name: "share_subscription_decision_records");

            migrationBuilder.DropTable(
                name: "teller_cash_transfers");

            migrationBuilder.DropTable(
                name: "AspNetRoles");

            migrationBuilder.DropTable(
                name: "EmployeeLeaveRequests");

            migrationBuilder.DropTable(
                name: "fixed_assets");

            migrationBuilder.DropTable(
                name: "inventory_stock_movements");

            migrationBuilder.DropTable(
                name: "journal_voucher_lines");

            migrationBuilder.DropTable(
                name: "loan_application_disbursement_requests");

            migrationBuilder.DropTable(
                name: "loan_application_repayment_entries");

            migrationBuilder.DropTable(
                name: "loan_application_restructuring_requests");

            migrationBuilder.DropTable(
                name: "loan_accounts");

            migrationBuilder.DropTable(
                name: "notification_messages");

            migrationBuilder.DropTable(
                name: "organization_user_assignments");

            migrationBuilder.DropTable(
                name: "deposit_accounts");

            migrationBuilder.DropTable(
                name: "payroll_runs");

            migrationBuilder.DropTable(
                name: "share_accounts");

            migrationBuilder.DropTable(
                name: "share_subscriptions");

            migrationBuilder.DropTable(
                name: "LeaveTypes");

            migrationBuilder.DropTable(
                name: "employees");

            migrationBuilder.DropTable(
                name: "inventory_purchase_order_lines");

            migrationBuilder.DropTable(
                name: "stock_locations");

            migrationBuilder.DropTable(
                name: "teller_sessions");

            migrationBuilder.DropTable(
                name: "loan_application_repayment_installments");

            migrationBuilder.DropTable(
                name: "AspNetUsers");

            migrationBuilder.DropTable(
                name: "organization_roles");

            migrationBuilder.DropTable(
                name: "deposit_product_policy_versions");

            migrationBuilder.DropTable(
                name: "members");

            migrationBuilder.DropTable(
                name: "membership_applications");

            migrationBuilder.DropTable(
                name: "share_product_policy_versions");

            migrationBuilder.DropTable(
                name: "inventory_items");

            migrationBuilder.DropTable(
                name: "inventory_purchase_orders");

            migrationBuilder.DropTable(
                name: "branch_business_days");

            migrationBuilder.DropTable(
                name: "loan_application_repayment_schedules");

            migrationBuilder.DropTable(
                name: "deposit_products");

            migrationBuilder.DropTable(
                name: "share_products");

            migrationBuilder.DropTable(
                name: "suppliers");

            migrationBuilder.DropTable(
                name: "loan_applications");

            migrationBuilder.DropTable(
                name: "customers");

            migrationBuilder.DropTable(
                name: "loan_product_policy_versions");

            migrationBuilder.DropTable(
                name: "loan_products");

            migrationBuilder.DropTable(
                name: "organizations");

            migrationBuilder.DropTable(
                name: "branches");

            migrationBuilder.DropTable(
                name: "chart_of_accounts");

            migrationBuilder.DropTable(
                name: "journal_postings");

            migrationBuilder.DropTable(
                name: "journal_vouchers");
        }
    }
}
