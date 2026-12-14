using Credora.Infrastructure.Identity;

namespace Credora.Api.Authorization;

public sealed record DefaultOrganizationRole(string Code, string Name, IReadOnlyList<string> Permissions);

public static class DefaultOrganizationRoleCatalog
{
    public static IReadOnlyList<DefaultOrganizationRole> All { get; } =
    [
        new("BRANCH_MANAGER", "Branch Manager",
        [
            PermissionCodes.BranchRead,
            PermissionCodes.BranchManage,
            PermissionCodes.BranchBusinessDaysRead,
            PermissionCodes.BranchBusinessDaysOpen,
            PermissionCodes.BranchBusinessDaysClose,
            PermissionCodes.TellerSessionsRead,
            PermissionCodes.TellerSessionsOpen,
            PermissionCodes.TellerSessionsClose,
            PermissionCodes.ReportRead
        ]),
        new("TELLER_CASHIER", "Teller / Cashier",
        [
            PermissionCodes.BranchRead,
            PermissionCodes.BranchBusinessDaysRead,
            PermissionCodes.TellerSessionsRead,
            PermissionCodes.TellerSessionsOpen,
            PermissionCodes.TellerSessionsClose,
            PermissionCodes.TellerCashTransactionsRecord,
            PermissionCodes.CustomerRead,
            PermissionCodes.DepositProductRead,
            PermissionCodes.DepositAccountRead,
            PermissionCodes.DepositAccountOpen
        ]),
        new("LOAN_OFFICER", "Loan Officer",
        [
            PermissionCodes.CustomerRead,
            PermissionCodes.CustomerCreate,
            PermissionCodes.LoanProductRead,
            PermissionCodes.LoanApplicationRead,
            PermissionCodes.LoanApplicationCreate,
            PermissionCodes.LoanApplicationSubmit,
            PermissionCodes.LoanApplicationAssess,
            PermissionCodes.LoanApplicationSecurityCapture
        ]),
        new("ACCOUNTANT", "Accountant",
        [
            PermissionCodes.ChartOfAccountsRead,
            PermissionCodes.ChartOfAccountsManage,
            PermissionCodes.JournalVouchersRead,
            PermissionCodes.JournalVouchersManage,
            PermissionCodes.AccountingPeriodsRead,
            PermissionCodes.AccountingPeriodsManage,
            PermissionCodes.PaymentsRead,
            PermissionCodes.PaymentsRecord,
            PermissionCodes.PaymentsReconcile,
            PermissionCodes.ReportRead,
            PermissionCodes.ReportExport
        ]),
        new("HR_OFFICER", "HR Officer",
        [
            PermissionCodes.HRRead,
            PermissionCodes.HRManage,
            PermissionCodes.HRPayrollManage
        ]),
        new("READ_ONLY_AUDITOR", "Read-only Auditor",
        [
            PermissionCodes.BranchRead,
            PermissionCodes.BranchBusinessDaysRead,
            PermissionCodes.TellerSessionsRead,
            PermissionCodes.CustomerRead,
            PermissionCodes.MembershipRead,
            PermissionCodes.MemberRead,
            PermissionCodes.ShareProductRead,
            PermissionCodes.DepositProductRead,
            PermissionCodes.DepositAccountRead,
            PermissionCodes.LoanProductRead,
            PermissionCodes.LoanApplicationRead,
            PermissionCodes.ChartOfAccountsRead,
            PermissionCodes.JournalVouchersRead,
            PermissionCodes.AccountingPeriodsRead,
            PermissionCodes.PaymentsRead,
            PermissionCodes.InventoryRead,
            PermissionCodes.HRRead,
            PermissionCodes.ReportRead,
            PermissionCodes.NotificationsRead,
            PermissionCodes.AuditRead
        ])
    ];

    public static List<OrganizationRole> CreateForOrganization(Guid organizationId) =>
        All.Select(role => new OrganizationRole
        {
            OrganizationId = organizationId,
            Code = role.Code,
            Name = role.Name,
            Permissions = role.Permissions.Select(permission => new OrganizationRolePermission
            {
                OrganizationId = organizationId,
                PermissionCode = permission
            }).ToList()
        }).ToList();
}
