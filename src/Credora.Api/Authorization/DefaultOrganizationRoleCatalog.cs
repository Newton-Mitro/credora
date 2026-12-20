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
            PermissionCodes.TellerSessionsTransfer,
            PermissionCodes.LoanApplicationApproveRestructuring,
            PermissionCodes.LoanApplicationManageLifecycle,
            PermissionCodes.LoanApplicationReverseRepayment,
            PermissionCodes.LoanApplicationReverseCharge,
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
            PermissionCodes.DepositAccountOpen,
            PermissionCodes.PaymentsRead,
            PermissionCodes.PaymentsRecord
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
            PermissionCodes.LoanApplicationSecurityCapture,
            PermissionCodes.LoanApplicationRecordDisbursement,
            PermissionCodes.LoanApplicationRecordRepaymentSchedule,
            PermissionCodes.LoanApplicationAccrueInterest,
            PermissionCodes.LoanApplicationAssessLateFee,
            PermissionCodes.LoanApplicationRecordRestructuringRequest
        ]),
        new("MEMBERSHIP_OFFICER", "Membership Officer",
        [
            PermissionCodes.CustomerRead,
            PermissionCodes.CustomerCreate,
            PermissionCodes.MembershipRead,
            PermissionCodes.MembershipApply,
            PermissionCodes.MembershipReview,
            PermissionCodes.MembershipSubscriptionRecord,
            PermissionCodes.MemberRead,
            PermissionCodes.MemberManage,
            PermissionCodes.ShareProductRead
        ]),
        new("DEPOSIT_OFFICER", "Deposit Officer",
        [
            PermissionCodes.CustomerRead,
            PermissionCodes.DepositProductRead,
            PermissionCodes.DepositAccountRead,
            PermissionCodes.DepositAccountOpen,
            PermissionCodes.PaymentsRead,
            PermissionCodes.PaymentsRecord
        ]),
        new("CREDIT_ANALYST", "Credit Analyst",
        [
            PermissionCodes.CustomerRead,
            PermissionCodes.ChartOfAccountsRead,
            PermissionCodes.LoanProductRead,
            PermissionCodes.LoanProductManage,
            PermissionCodes.LoanApplicationRead,
            PermissionCodes.LoanApplicationAssess,
            PermissionCodes.LoanApplicationSecurityCapture,
            PermissionCodes.LoanApplicationRecordRestructuringRequest,
            PermissionCodes.ReportRead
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
            PermissionCodes.LoanApplicationApproveRestructuring,
            PermissionCodes.ReportRead,
            PermissionCodes.ReportExport
        ]),
        new("FINANCE_MANAGER", "Finance Manager",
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
            PermissionCodes.LoanApplicationApproveRestructuring,
            PermissionCodes.LoanApplicationManageLifecycle,
            PermissionCodes.LoanApplicationReverseRepayment,
            PermissionCodes.ReportRead,
            PermissionCodes.ReportExport,
            PermissionCodes.AuditRead
        ]),
        new("HR_OFFICER", "HR Officer",
        [
            PermissionCodes.HRRead,
            PermissionCodes.HRManage,
            PermissionCodes.HRLeaveRead,
            PermissionCodes.HRLeaveManage,
            PermissionCodes.HRPayrollManage
        ]),
        new("PAYROLL_OFFICER", "Payroll Officer",
        [
            PermissionCodes.HRRead,
            PermissionCodes.HRManage,
            PermissionCodes.HRPayrollManage,
            PermissionCodes.ReportRead
        ]),
        new("INVENTORY_OFFICER", "Inventory Officer",
        [
            PermissionCodes.InventoryRead,
            PermissionCodes.InventoryManage,
            PermissionCodes.ReportRead
        ]),
        new("NOTIFICATIONS_OFFICER", "Notifications Officer",
        [
            PermissionCodes.NotificationsRead,
            PermissionCodes.NotificationsManage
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
            PermissionCodes.AuditRead,
            PermissionCodes.ReportExport
        ]),
        new("MAKER", "Maker",
        [
            PermissionCodes.BranchRead,
            PermissionCodes.BranchBusinessDaysRead,
            PermissionCodes.TellerSessionsRead,
            PermissionCodes.TellerSessionsOpen,
            PermissionCodes.TellerSessionsClose,
            PermissionCodes.TellerCashTransactionsRecord,
            PermissionCodes.CustomerRead,
            PermissionCodes.CustomerCreate,
            PermissionCodes.MembershipRead,
            PermissionCodes.MembershipApply,
            PermissionCodes.MembershipSubscriptionRecord,
            PermissionCodes.MemberRead,
            PermissionCodes.ShareProductRead,
            PermissionCodes.DepositProductRead,
            PermissionCodes.DepositAccountRead,
            PermissionCodes.DepositAccountOpen,
            PermissionCodes.LoanProductRead,
            PermissionCodes.LoanApplicationRead,
            PermissionCodes.LoanApplicationCreate,
            PermissionCodes.LoanApplicationSubmit,
            PermissionCodes.LoanApplicationSecurityCapture,
            PermissionCodes.LoanApplicationDisbursementRequest,
            PermissionCodes.LoanApplicationRecordRepaymentSchedule,
            PermissionCodes.LoanApplicationRecordRepayment,
            PermissionCodes.LoanApplicationRecordRestructuringRequest,
            PermissionCodes.LoanApplicationLifecycleRequest,
            PermissionCodes.LoanApplicationRepaymentReversalRequest,
            PermissionCodes.LoanApplicationChargeReversalRequest,
            PermissionCodes.ChartOfAccountsRead,
            PermissionCodes.JournalVouchersRead,
            PermissionCodes.JournalVouchersManage,
            PermissionCodes.AccountingPeriodsRead,
            PermissionCodes.PaymentsRead,
            PermissionCodes.PaymentsRecord,
            PermissionCodes.InventoryRead,
            PermissionCodes.InventoryPurchaseOrderRecord,
            PermissionCodes.InventoryStockMovementRecord,
            PermissionCodes.HRRead,
            PermissionCodes.HRPayrollManage
        ]),
        new("CHECKER", "Checker",
        [
            PermissionCodes.BranchRead,
            PermissionCodes.BranchBusinessDaysRead,
            PermissionCodes.TellerSessionsRead,
            PermissionCodes.TellerCashTransactionsApprove,
            PermissionCodes.CustomerRead,
            PermissionCodes.CustomerVerify,
            PermissionCodes.MembershipRead,
            PermissionCodes.MembershipReview,
            PermissionCodes.MembershipSubscriptionApprove,
            PermissionCodes.MembershipFinalApprove,
            PermissionCodes.MemberRead,
            PermissionCodes.MemberManage,
            PermissionCodes.ShareProductRead,
            PermissionCodes.DepositProductRead,
            PermissionCodes.DepositAccountRead,
            PermissionCodes.DepositAccountApprove,
            PermissionCodes.LoanProductRead,
            PermissionCodes.LoanApplicationRead,
            PermissionCodes.LoanApplicationAssess,
            PermissionCodes.LoanApplicationApprove,
            PermissionCodes.LoanApplicationSanction,
            PermissionCodes.LoanApplicationApproveDisbursement,
            PermissionCodes.LoanApplicationConfirmRepayment,
            PermissionCodes.LoanApplicationAssessRestructuringRequest,
            PermissionCodes.LoanApplicationApproveRestructuring,
            PermissionCodes.LoanApplicationApproveLifecycleAction,
            PermissionCodes.LoanApplicationApproveRepaymentReversal,
            PermissionCodes.LoanApplicationApproveChargeReversal,
            PermissionCodes.ChartOfAccountsRead,
            PermissionCodes.JournalVouchersRead,
            PermissionCodes.JournalVouchersPost,
            PermissionCodes.AccountingPeriodsRead,
            PermissionCodes.PaymentsRead,
            PermissionCodes.PaymentsConfirm,
            PermissionCodes.InventoryRead,
            PermissionCodes.InventoryPurchaseOrderApprove,
            PermissionCodes.InventoryStockMovementApprove,
            PermissionCodes.HRRead,
            PermissionCodes.HRLeaveRead,
            PermissionCodes.HRLeaveApprove,
            PermissionCodes.HRPayrollApprove
        ])
    ];

    public static List<OrganizationRole> CreateForOrganization(Guid organizationId) =>
        All.Select(role =>
        {
            var permissions = role.Code == "READ_ONLY_AUDITOR"
                ? role.Permissions
                : role.Permissions.Append(PermissionCodes.HRLeaveRequest);
            return new OrganizationRole
            {
                OrganizationId = organizationId,
                Code = role.Code,
                Name = role.Name,
                Permissions = permissions.Distinct().Select(permission => new OrganizationRolePermission
                {
                    OrganizationId = organizationId,
                    PermissionCode = permission
                }).ToList()
            };
        }).ToList();
}
