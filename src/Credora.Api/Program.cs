using System.Security.Cryptography;
using System.Text;
using Credora.Api.Auth;
using Credora.Api.Authorization;
using Credora.Api.Documents;
using Credora.Api.Profiles;
using Credora.Api.Audit;
using Credora.Api.Email;
using Credora.Api.Notifications;
using Credora.Api.Loans;
using Credora.Application.Abstractions;
using Credora.Infrastructure.Data;
using Credora.Infrastructure.Audit;
using Credora.Infrastructure.Identity;
using Credora.Infrastructure.Organization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;

var builder = WebApplication.CreateBuilder(args);

var configuredSigningKey = builder.Configuration["Authentication:SigningKey"];
var useEphemeralDevelopmentKey = string.IsNullOrWhiteSpace(configuredSigningKey);
if (useEphemeralDevelopmentKey && !builder.Environment.IsDevelopment())
{
    throw new InvalidOperationException("Authentication:SigningKey must be configured outside Development.");
}

var signingKey = useEphemeralDevelopmentKey
    ? RandomNumberGenerator.GetBytes(64)
    : Encoding.UTF8.GetBytes(configuredSigningKey!);
if (signingKey.Length < 32)
{
    throw new InvalidOperationException("Authentication:SigningKey must contain at least 32 UTF-8 bytes.");
}

var tokenSettings = new JwtTokenSettings(
    builder.Configuration["Authentication:Issuer"] ?? "Credora",
    builder.Configuration["Authentication:Audience"] ?? "Credora.StaffPortal",
    signingKey,
    AccessTokenMinutes: 15,
    RefreshTokenDays: 30);

builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddHttpContextAccessor();
var dataProtection = builder.Services.AddDataProtection().SetApplicationName("Credora");
var dataProtectionKeysPath = builder.Configuration["Authentication:DataProtectionKeysPath"];
if (!string.IsNullOrWhiteSpace(dataProtectionKeysPath))
{
    dataProtection.PersistKeysToFileSystem(new DirectoryInfo(dataProtectionKeysPath));
}
builder.Services.Configure<SmtpEmailOptions>(builder.Configuration.GetSection("Email:Smtp"));
if (builder.Environment.IsDevelopment())
{
    builder.Services.AddSingleton<IEmailDelivery, DevelopmentLogEmailDelivery>();
}
else
{
    builder.Services.AddSingleton<IEmailDelivery, SmtpEmailDelivery>();
}
builder.Services.Configure<CustomerDocumentOptions>(builder.Configuration.GetSection("CustomerDocuments"));
builder.Services.AddSingleton<ICustomerDocumentStorage, LocalCustomerDocumentStorage>();
builder.Services.AddSingleton<IProfilePhotoStorage, LocalProfilePhotoStorage>();
builder.Services.AddSingleton<IDocumentMalwareScanner, ClamAvMalwareScanner>();
builder.Services.AddDbContext<CredoraDbContext>(options =>
    options.UseNpgsql(builder.Configuration.GetConnectionString("Credora")));
builder.Services.AddScoped<NotificationDispatchService>();
builder.Services.AddHostedService<NotificationDeliveryWorker>();
builder.Services.AddScoped<LoanDueDateAutomationService>();
builder.Services.AddHostedService<LoanDueDateAutomationWorker>();
builder.Services.AddIdentityCore<CredoraUser>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 12;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(15);
        options.Tokens.AuthenticatorTokenProvider = TokenOptions.DefaultAuthenticatorProvider;
    })
    .AddEntityFrameworkStores<CredoraDbContext>()
    .AddDefaultTokenProviders();
builder.Services.AddSingleton(tokenSettings);
builder.Services.AddSingleton<JwtTokenIssuer>();
builder.Services.AddSingleton<MfaEmailOtpCodeHasher>();
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddScoped<MfaEmailOtpService>();
builder.Services.AddScoped<AuditChangeRecorder>();
builder.Services.AddScoped<RequestOrganizationContext>();
builder.Services.AddScoped<IOrganizationContext>(services =>
    services.GetRequiredService<RequestOrganizationContext>());
builder.Services.AddScoped<ICurrentActorContext>(services =>
    services.GetRequiredService<RequestOrganizationContext>());

builder.Services
    .AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false;
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = tokenSettings.Issuer,
            ValidateAudience = true,
            ValidAudience = tokenSettings.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(tokenSettings.SigningKey),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.FallbackPolicy = new AuthorizationPolicyBuilder()
        .RequireAuthenticatedUser()
        .Build();
    options.AddPolicy(PermissionCodes.PlatformAdministrator, policy =>
        policy.RequireAuthenticatedUser().RequireClaim("platform_admin", "true"));
    options.AddPolicy(PermissionCodes.BranchReadAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.BranchRead, PermissionCodes.BranchManage));
    options.AddPolicy(PermissionCodes.ShareProductAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.ShareProductRead, PermissionCodes.ShareProductManage));
    options.AddPolicy(PermissionCodes.ShareAccountAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.ShareAccountRead)
            .RequireClaim("permission", PermissionCodes.MemberRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead));
    options.AddPolicy(PermissionCodes.ShareAccountPurchaseAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.ShareAccountPurchase)
            .RequireClaim("permission", PermissionCodes.ShareAccountRead)
            .RequireClaim("permission", PermissionCodes.MemberRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireClaim("permission", PermissionCodes.BranchRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.ShareProductRead or
                    PermissionCodes.ShareProductManage))
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.TellerSessionsRead or
                    PermissionCodes.TellerSessionsOpen)));
    options.AddPolicy(PermissionCodes.ShareAccountOpenAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.ShareAccountOpen)
            .RequireClaim("permission", PermissionCodes.ShareAccountRead)
            .RequireClaim("permission", PermissionCodes.MemberRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.ShareProductRead or
                    PermissionCodes.ShareProductManage)));
    options.AddPolicy(PermissionCodes.ShareAccountApprovalAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.ShareAccountApprove)
            .RequireClaim("permission", PermissionCodes.ShareAccountRead)
            .RequireClaim("permission", PermissionCodes.MemberRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead));
    options.AddPolicy(PermissionCodes.MembershipFinalApprovalAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.MembershipFinalApprove)
            .RequireClaim("permission", PermissionCodes.MembershipRead)
            .RequireClaim("permission", PermissionCodes.MemberManage)
            .RequireClaim("permission", PermissionCodes.CustomerRead));
    options.AddPolicy(PermissionCodes.MemberCertificateReadAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.MemberRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead));
    options.AddPolicy(PermissionCodes.DepositProductAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.DepositProductRead, PermissionCodes.DepositProductManage));
    options.AddPolicy(PermissionCodes.DepositAccountAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.DepositAccountRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead));
    options.AddPolicy(PermissionCodes.DepositAccountOpenAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.DepositAccountOpen)
            .RequireClaim("permission", PermissionCodes.DepositAccountRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.DepositProductRead or
                    PermissionCodes.DepositProductManage)));
    options.AddPolicy(PermissionCodes.DepositAccountApprovalAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.DepositAccountApprove)
            .RequireClaim("permission", PermissionCodes.DepositAccountRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead));
    options.AddPolicy(PermissionCodes.LoanProductAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.LoanProductRead, PermissionCodes.LoanProductManage));
    options.AddPolicy(PermissionCodes.LoanApplicationDraftCreate, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.LoanApplicationCreate)
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanProductRead or PermissionCodes.LoanProductManage)));
    options.AddPolicy(PermissionCodes.LoanApplicationRestructuringApprovalAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.LoanApplicationApproveRestructuring)
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead));
    options.AddPolicy(PermissionCodes.LoanApplicationLifecycleAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.LoanApplicationManageLifecycle)
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead));
    options.AddPolicy(PermissionCodes.LoanApplicationRepaymentReversalAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.LoanApplicationReverseRepayment)
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead));
    options.AddPolicy(PermissionCodes.LoanApplicationChargeReversalAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.LoanApplicationReverseCharge)
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead));
    options.AddPolicy(PermissionCodes.LoanApplicationRepaymentReversalRequest, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanApplicationRepaymentReversalRequest or
                    PermissionCodes.LoanApplicationReverseRepayment))
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead));
    options.AddPolicy(PermissionCodes.LoanApplicationApproveRepaymentReversal, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanApplicationApproveRepaymentReversal or
                    PermissionCodes.LoanApplicationReverseRepayment))
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead));
    options.AddPolicy(PermissionCodes.LoanApplicationChargeReversalRequest, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanApplicationChargeReversalRequest or
                    PermissionCodes.LoanApplicationReverseCharge))
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead));
    options.AddPolicy(PermissionCodes.LoanApplicationApproveChargeReversal, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanApplicationApproveChargeReversal or
                    PermissionCodes.LoanApplicationReverseCharge))
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead));
    options.AddPolicy(PermissionCodes.LoanApplicationLifecycleRequest, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanApplicationLifecycleRequest or
                    PermissionCodes.LoanApplicationManageLifecycle))
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead));
    options.AddPolicy(PermissionCodes.LoanApplicationApproveLifecycleAction, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanApplicationApproveLifecycleAction or
                    PermissionCodes.LoanApplicationManageLifecycle))
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead));
    options.AddPolicy(PermissionCodes.LoanApplicationSubmitAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.LoanApplicationSubmit)
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanProductRead or PermissionCodes.LoanProductManage)));
    options.AddPolicy(PermissionCodes.LoanApplicationAssessmentAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.LoanApplicationAssess)
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanProductRead or PermissionCodes.LoanProductManage)));
    options.AddPolicy(PermissionCodes.LoanApplicationApprovalAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.LoanApplicationApprove)
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanProductRead or PermissionCodes.LoanProductManage)));
    options.AddPolicy(PermissionCodes.LoanApplicationSecurityCaptureAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.LoanApplicationSecurityCapture)
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanProductRead or PermissionCodes.LoanProductManage)));
    options.AddPolicy(PermissionCodes.LoanApplicationSanctionAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.LoanApplicationSanction)
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanProductRead or PermissionCodes.LoanProductManage)));
    options.AddPolicy(PermissionCodes.LoanApplicationDisbursementAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.LoanApplicationRecordDisbursement)
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanProductRead or PermissionCodes.LoanProductManage)));
    options.AddPolicy(PermissionCodes.LoanApplicationDisbursementRequest, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanApplicationDisbursementRequest or
                    PermissionCodes.LoanApplicationRecordDisbursement))
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanProductRead or PermissionCodes.LoanProductManage)));
    options.AddPolicy(PermissionCodes.LoanApplicationApproveDisbursement, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanApplicationApproveDisbursement or
                    PermissionCodes.LoanApplicationRecordDisbursement))
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanProductRead or PermissionCodes.LoanProductManage)));
    options.AddPolicy(PermissionCodes.LoanApplicationRepaymentScheduleAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.LoanApplicationRecordRepaymentSchedule)
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanProductRead or PermissionCodes.LoanProductManage)));
    options.AddPolicy(PermissionCodes.LoanApplicationRepaymentAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.LoanApplicationRecordRepayment)
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanProductRead or PermissionCodes.LoanProductManage)));
    options.AddPolicy(PermissionCodes.LoanApplicationInterestAccrualAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.LoanApplicationAccrueInterest)
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead));
    options.AddPolicy(PermissionCodes.LoanApplicationLateFeeAssessmentAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.LoanApplicationAssessLateFee)
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead));
    options.AddPolicy(PermissionCodes.LoanApplicationRepaymentConfirmationAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.LoanApplicationConfirmRepayment)
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanProductRead or PermissionCodes.LoanProductManage)));
    options.AddPolicy(PermissionCodes.LoanApplicationRestructuringRequestAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.LoanApplicationRecordRestructuringRequest)
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanProductRead or PermissionCodes.LoanProductManage)));
    options.AddPolicy(PermissionCodes.LoanApplicationRestructuringAssessmentAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.LoanApplicationAssessRestructuringRequest)
            .RequireClaim("permission", PermissionCodes.LoanApplicationRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.LoanProductRead or PermissionCodes.LoanProductManage)));
    options.AddPolicy(PermissionCodes.ChartOfAccountsAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.ChartOfAccountsRead or PermissionCodes.ChartOfAccountsManage)));
    options.AddPolicy(PermissionCodes.JournalVouchersAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.JournalVouchersRead or
                    PermissionCodes.JournalVouchersManage or PermissionCodes.JournalVouchersPost)));
    options.AddPolicy(PermissionCodes.JournalVouchersManageAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.JournalVouchersManage)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.ChartOfAccountsRead or PermissionCodes.ChartOfAccountsManage)));
    options.AddPolicy(PermissionCodes.JournalVouchersPostAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.JournalVouchersPost));
    options.AddPolicy(PermissionCodes.AccountingPeriodsAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.AccountingPeriodsRead or
                    PermissionCodes.AccountingPeriodsManage or PermissionCodes.AccountingPeriodsClose)));
    options.AddPolicy(PermissionCodes.PaymentsAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.PaymentsRead));
    options.AddPolicy(PermissionCodes.InventoryAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission",
                PermissionCodes.InventoryRead,
                PermissionCodes.InventoryManage,
                PermissionCodes.InventoryPurchaseOrderRecord,
                PermissionCodes.InventoryPurchaseOrderApprove,
                PermissionCodes.InventoryStockMovementRecord,
                PermissionCodes.InventoryStockMovementApprove));
    options.AddPolicy(PermissionCodes.InventoryPurchaseOrderRecord, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.InventoryPurchaseOrderRecord or
                    PermissionCodes.InventoryManage)));
    options.AddPolicy(PermissionCodes.InventoryPurchaseOrderApprove, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.InventoryPurchaseOrderApprove or
                    PermissionCodes.InventoryManage)));
    options.AddPolicy(PermissionCodes.InventoryStockMovementRecord, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.InventoryStockMovementRecord or
                    PermissionCodes.InventoryManage)));
    options.AddPolicy(PermissionCodes.InventoryStockMovementApprove, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.InventoryStockMovementApprove or
                    PermissionCodes.InventoryManage)));
    options.AddPolicy(PermissionCodes.HRAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.HRRead, PermissionCodes.HRManage,
                PermissionCodes.HRPayrollManage, PermissionCodes.HRPayrollApprove));
    options.AddPolicy(PermissionCodes.HRLeaveAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.HRLeaveRequest, PermissionCodes.HRLeaveRead,
                PermissionCodes.HRLeaveManage, PermissionCodes.HRLeaveApprove));
    options.AddPolicy(PermissionCodes.HRLeaveSubmit, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.HRLeaveRequest or PermissionCodes.HRLeaveManage)));
    options.AddPolicy(PermissionCodes.ReportAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.ReportRead));
    options.AddPolicy(PermissionCodes.NotificationsAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.NotificationsRead, PermissionCodes.NotificationsManage));
    options.AddPolicy("MemberPortal", policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("member_portal", "true"));
    options.AddPolicy(PermissionCodes.BranchBusinessDaysAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.BranchRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.BranchBusinessDaysRead or
                    PermissionCodes.BranchBusinessDaysOpen or PermissionCodes.BranchBusinessDaysClose)));
    options.AddPolicy(PermissionCodes.TellerSessionsAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.BranchRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.TellerSessionsRead or
                    PermissionCodes.TellerSessionsOpen or PermissionCodes.TellerSessionsClose or
                    PermissionCodes.TellerSessionsTransfer)));
    options.AddPolicy(PermissionCodes.TellerSessionsTransferAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.BranchRead)
            .RequireClaim("permission", PermissionCodes.TellerSessionsTransfer));
    options.AddPolicy(PermissionCodes.TellerCashTransactionsAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.BranchRead)
            .RequireClaim("permission", PermissionCodes.DepositAccountRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireAssertion(context => context.User.FindAll("permission")
            .Any(claim => claim.Value is PermissionCodes.TellerCashTransactionsRecord or
                PermissionCodes.TellerCashTransactionsApprove) &&
            context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.TellerSessionsRead or
                    PermissionCodes.TellerSessionsOpen)));
    options.AddPolicy(PermissionCodes.TellerCashTransactionsRecordAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.BranchRead)
            .RequireClaim("permission", PermissionCodes.TellerCashTransactionsRecord)
            .RequireClaim("permission", PermissionCodes.TellerSessionsOpen)
            .RequireClaim("permission", PermissionCodes.DepositAccountRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireAssertion(context => context.User.FindAll("permission")
                .Any(claim => claim.Value is PermissionCodes.DepositProductRead or
                    PermissionCodes.DepositProductManage)));
    options.AddPolicy(PermissionCodes.TellerCashTransactionsApproveAccess, policy =>
        policy.RequireAuthenticatedUser()
            .RequireClaim("organization_id")
            .RequireClaim("permission", PermissionCodes.TellerCashTransactionsApprove)
            .RequireClaim("permission", PermissionCodes.BranchRead)
            .RequireClaim("permission", PermissionCodes.TellerSessionsRead)
            .RequireClaim("permission", PermissionCodes.DepositAccountRead)
            .RequireClaim("permission", PermissionCodes.CustomerRead)
            .RequireClaim("permission", PermissionCodes.JournalVouchersPost)
            .RequireClaim("permission", PermissionCodes.ChartOfAccountsRead)
            .RequireClaim("permission", PermissionCodes.AccountingPeriodsRead));

    foreach (var permission in new[]
             {
                 PermissionCodes.OrganizationStaffManage,
                 PermissionCodes.BranchRead,
                 PermissionCodes.BranchManage,
                 PermissionCodes.BranchBusinessDaysRead,
                 PermissionCodes.BranchBusinessDaysOpen,
                 PermissionCodes.BranchBusinessDaysClose,
                 PermissionCodes.TellerSessionsRead,
                 PermissionCodes.TellerSessionsOpen,
                 PermissionCodes.TellerSessionsClose,
                 PermissionCodes.TellerSessionsTransfer,
                 PermissionCodes.TellerCashTransactionsRecord,
                 PermissionCodes.TellerCashTransactionsApprove,
                 PermissionCodes.CustomerRead,
                 PermissionCodes.CustomerCreate,
                 PermissionCodes.CustomerVerify,
                 PermissionCodes.MembershipRead,
                 PermissionCodes.MembershipApply,
                 PermissionCodes.MembershipReview,
                 PermissionCodes.MembershipFinalApprove,
                 PermissionCodes.MemberRead,
                 PermissionCodes.MemberManage,
                 PermissionCodes.ShareProductRead,
                 PermissionCodes.ShareProductManage,
                 PermissionCodes.DepositProductRead,
                 PermissionCodes.DepositProductManage,
                 PermissionCodes.LoanProductRead,
                 PermissionCodes.LoanProductManage,
                 PermissionCodes.LoanApplicationRead,
                 PermissionCodes.LoanApplicationCreate,
                 PermissionCodes.LoanApplicationSubmit,
                 PermissionCodes.LoanApplicationAssess,
                 PermissionCodes.LoanApplicationApprove,
                 PermissionCodes.LoanApplicationSecurityCapture,
                 PermissionCodes.LoanApplicationSanction,
                 PermissionCodes.LoanApplicationRecordDisbursement,
                 PermissionCodes.LoanApplicationRecordRepaymentSchedule,
                 PermissionCodes.LoanApplicationRecordRepayment,
                 PermissionCodes.LoanApplicationConfirmRepayment,
                 PermissionCodes.LoanApplicationRecordRestructuringRequest,
                 PermissionCodes.LoanApplicationAssessRestructuringRequest,
                 PermissionCodes.ChartOfAccountsRead,
                 PermissionCodes.ChartOfAccountsManage,
                 PermissionCodes.JournalVouchersRead,
                 PermissionCodes.JournalVouchersManage,
                 PermissionCodes.JournalVouchersPost,
                 PermissionCodes.AccountingPeriodsRead,
                 PermissionCodes.AccountingPeriodsManage,
                 PermissionCodes.AccountingPeriodsClose,
                 PermissionCodes.PaymentsRead,
                 PermissionCodes.PaymentsRecord,
                 PermissionCodes.PaymentsConfirm,
                 PermissionCodes.PaymentsReconcile,
                 PermissionCodes.InventoryRead,
                 PermissionCodes.InventoryManage,
                 PermissionCodes.HRRead,
                 PermissionCodes.HRManage,
                 PermissionCodes.HRLeaveRequest,
                 PermissionCodes.HRLeaveRead,
                 PermissionCodes.HRLeaveManage,
                 PermissionCodes.HRLeaveApprove,
                 PermissionCodes.HRPayrollManage,
                 PermissionCodes.HRPayrollApprove,
                 PermissionCodes.ReportRead,
                 PermissionCodes.ReportExport,
                 PermissionCodes.NotificationsRead,
                 PermissionCodes.NotificationsManage,
                 PermissionCodes.AuditRead
             })
    {
        options.AddPolicy(permission, policy =>
            policy.RequireAuthenticatedUser()
                .RequireClaim("organization_id")
                .RequireClaim("permission", permission));
    }
});

var app = builder.Build();

if (useEphemeralDevelopmentKey)
{
    app.Logger.LogWarning("Using an ephemeral development JWT signing key; tokens will expire when the API restarts.");
}

await PlatformAdministratorBootstrapper.InitializeAsync(
    app.Services,
    builder.Configuration,
    app.Logger);

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseHttpsRedirection();
app.UseRouting();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}
app.UseAuthentication();
app.UseMiddleware<OrganizationScopeMiddleware>();
app.UseAuthorization();
app.UseMiddleware<AuditMiddleware>();
app.MapControllers();

app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy",
    service = "Credora API",
    timestamp = DateTimeOffset.UtcNow
})).AllowAnonymous();

app.MapGet("/health/ready", async (
    CredoraDbContext db,
    CancellationToken cancellationToken,
    ILoggerFactory loggerFactory) =>
{
    try
    {
        var canConnect = await db.Database.CanConnectAsync(cancellationToken);
        return canConnect
            ? Results.Ok(new
            {
                status = "ready",
                database = "connected",
                timestamp = DateTimeOffset.UtcNow
            })
            : Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
    catch (Exception exception)
    {
        loggerFactory.CreateLogger("HealthReady")
            .LogError(exception, "Database readiness check failed.");
        return Results.StatusCode(StatusCodes.Status503ServiceUnavailable);
    }
}).AllowAnonymous();

app.Run();
