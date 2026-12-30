using Credora.Infrastructure.Identity;

namespace Credora.Api.Authorization;

public static class OrganizationPermissionCatalog
{
    private static readonly HashSet<string> AllowedPermissions =
    [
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
        PermissionCodes.ShareAccountRead,
        PermissionCodes.ShareAccountOpen,
        PermissionCodes.ShareAccountPurchase,
        PermissionCodes.ShareAccountApprove,
        PermissionCodes.DepositProductRead,
        PermissionCodes.DepositProductManage,
        PermissionCodes.DepositAccountRead,
        PermissionCodes.DepositAccountOpen,
        PermissionCodes.DepositAccountApprove,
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
        PermissionCodes.LoanApplicationDisbursementRequest,
        PermissionCodes.LoanApplicationApproveDisbursement,
        PermissionCodes.LoanApplicationRecordRepaymentSchedule,
        PermissionCodes.LoanApplicationRecordRepayment,
        PermissionCodes.LoanApplicationAccrueInterest,
        PermissionCodes.LoanApplicationAssessLateFee,
        PermissionCodes.LoanApplicationConfirmRepayment,
        PermissionCodes.LoanApplicationRecordRestructuringRequest,
        PermissionCodes.LoanApplicationAssessRestructuringRequest,
        PermissionCodes.LoanApplicationApproveRestructuring,
        PermissionCodes.LoanApplicationManageLifecycle,
        PermissionCodes.LoanApplicationLifecycleRequest,
        PermissionCodes.LoanApplicationApproveLifecycleAction,
        PermissionCodes.LoanApplicationReverseRepayment,
        PermissionCodes.LoanApplicationRepaymentReversalRequest,
        PermissionCodes.LoanApplicationApproveRepaymentReversal,
        PermissionCodes.LoanApplicationReverseCharge,
        PermissionCodes.LoanApplicationChargeReversalRequest,
        PermissionCodes.LoanApplicationApproveChargeReversal,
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
        PermissionCodes.InventoryPurchaseOrderRecord,
        PermissionCodes.InventoryPurchaseOrderApprove,
        PermissionCodes.InventoryStockMovementRecord,
        PermissionCodes.InventoryStockMovementApprove,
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
    ];

    public static IReadOnlyCollection<string> All => AllowedPermissions;

    public static bool IsAllowed(string permission) => AllowedPermissions.Contains(permission);

    public static string[]? NormalizePermissions(IReadOnlyList<string>? requested)
    {
        if (requested is null || requested.Count == 0 || requested.Any(string.IsNullOrWhiteSpace)) return null;

        var permissions = requested.Select(x => x.Trim()).ToArray();
        return permissions.Distinct(StringComparer.Ordinal).Count() == permissions.Length &&
               permissions.All(IsAllowed)
            ? permissions
            : null;
    }

    public static OrganizationRole CreateOwnerRole(Guid organizationId) => new()
    {
        OrganizationId = organizationId,
        Code = "OWNER",
        Name = "Organization Owner",
        Permissions = AllowedPermissions.Select(permission => new OrganizationRolePermission
        {
            OrganizationId = organizationId,
            PermissionCode = permission
        }).ToList()
    };
}
