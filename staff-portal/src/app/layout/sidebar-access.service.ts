import { inject, Injectable } from '@angular/core';
import { AuthService } from '../auth/auth.service';

@Injectable({ providedIn: 'root' })
export class SidebarAccessService {
  private readonly auth = inject(AuthService);

  hasPermission(permission: string): boolean {
    return this.auth.hasActiveOrganizationPermission(permission);
  }

  hasMembershipApplicationAccess(): boolean {
    return this.hasAnyPermission('membership.read', 'membership.apply', 'membership.review');
  }

  hasMemberAccess(): boolean {
    return this.hasAnyPermission('members.read', 'members.manage');
  }

  hasShareProductAccess(): boolean {
    return this.hasAnyPermission('share-products.read', 'share-products.manage');
  }

  hasShareAccountAccess(): boolean {
    return this.hasPermission('share-accounts.read') &&
      this.hasPermission('members.read') &&
      this.hasPermission('customers.read');
  }

  hasDepositProductAccess(): boolean {
    return this.hasAnyPermission('deposit-products.read', 'deposit-products.manage');
  }

  hasDepositAccountAccess(): boolean {
    return this.hasPermission('deposit-accounts.read') &&
      this.hasPermission('customers.read');
  }

  hasLoanProductAccess(): boolean {
    return this.hasAnyPermission('loan-products.read', 'loan-products.manage');
  }

  hasLoanApplicationAccess(): boolean {
    return this.hasAnyPermission(
      'loan-applications.read',
      'loan-applications.create',
      'loan-applications.submit',
      'loan-applications.assess',
      'loan-applications.approve',
      'loan-applications.security-capture',
      'loan-applications.sanction',
      'loan-applications.record-disbursement',
      'loan-applications.disbursement-request',
      'loan-applications.approve-disbursement',
      'loan-applications.record-repayment-schedule',
      'loan-applications.record-repayment',
      'loan-applications.confirm-repayment',
      'loan-applications.accrue-interest',
      'loan-applications.assess-late-fee',
      'loan-applications.record-restructuring-request',
      'loan-applications.assess-restructuring-request',
      'loan-applications.approve-restructuring',
      'loan-applications.manage-lifecycle',
      'loan-applications.lifecycle-request',
      'loan-applications.approve-lifecycle-action',
      'loan-applications.reverse-repayment',
      'loan-applications.repayment-reversal-request',
      'loan-applications.approve-repayment-reversal',
      'loan-applications.reverse-charge',
      'loan-applications.charge-reversal-request',
      'loan-applications.approve-charge-reversal',
    );
  }

  hasPaymentsAccess(): boolean {
    return this.hasAnyPermission(
      'payments.read',
      'payments.record',
      'payments.confirm',
      'payments.reconcile',
    );
  }

  hasBranchBusinessDayAccess(): boolean {
    return this.hasPermission('branches.read') &&
      this.hasAnyPermission(
        'branches.business-days.read',
        'branches.business-days.open',
        'branches.business-days.close',
      );
  }

  hasTellerSessionAccess(): boolean {
    return this.hasPermission('branches.read') &&
      this.hasAnyPermission(
        'branches.teller-sessions.read',
        'branches.teller-sessions.open',
        'branches.teller-sessions.close',
        'branches.teller-sessions.transfer',
      );
  }

  hasTellerCashTransactionAccess(): boolean {
    const canReadDepositAccounts = this.hasPermission('deposit-accounts.read') &&
      this.hasPermission('customers.read') &&
      this.hasAnyPermission('deposit-products.read', 'deposit-products.manage');
    const canUseTellerSessions = this.hasAnyPermission(
      'branches.teller-sessions.read',
      'branches.teller-sessions.open',
    );
    const canAccessCashTransactions = this.hasAnyPermission(
      'branches.teller-cash-transactions.record',
      'branches.teller-cash-transactions.approve',
    );
    return this.hasPermission('branches.read') &&
      canReadDepositAccounts &&
      canUseTellerSessions &&
      canAccessCashTransactions;
  }

  hasChartOfAccountsAccess(): boolean {
    return this.hasAnyPermission(
      'accounting.chart-of-accounts.read',
      'accounting.chart-of-accounts.manage',
    );
  }

  hasJournalVoucherAccess(): boolean {
    const canManage = this.hasPermission('accounting.journal-vouchers.manage');
    return this.hasAnyPermission(
      'accounting.journal-vouchers.read',
      'accounting.journal-vouchers.post',
    ) || (canManage && this.hasChartOfAccountsAccess());
  }

  hasAccountingPeriodAccess(): boolean {
    return this.hasAnyPermission(
      'accounting.periods.read',
      'accounting.periods.manage',
      'accounting.periods.close',
    );
  }

  hasInventoryAccess(): boolean {
    return this.hasAnyPermission(
      'inventory.read',
      'inventory.manage',
      'inventory.purchase-orders.record',
      'inventory.purchase-orders.approve',
      'inventory.stock-movements.record',
      'inventory.stock-movements.approve',
    );
  }

  hasHREmployeeAccess(): boolean {
    return this.hasAnyPermission('hr.read', 'hr.manage');
  }

  hasLeaveAccess(): boolean {
    return this.hasAnyPermission('hr.leave.request', 'hr.leave.read', 'hr.leave.manage', 'hr.leave.approve');
  }

  hasPayrollAccess(): boolean {
    return this.hasHREmployeeAccess() ||
      this.hasAnyPermission('hr.payroll.manage', 'hr.payroll.approve');
  }

  hasNotificationsAccess(): boolean {
    return this.hasAnyPermission('notifications.read', 'notifications.manage');
  }

  hasReportsAccess(): boolean {
    return this.hasAnyPermission('reports.read', 'reports.export');
  }

  hasStaffAccessManagement(): boolean {
    return this.auth.currentUser()?.isPlatformAdministrator === true ||
      this.hasPermission('organization.staff.manage');
  }

  private hasAnyPermission(...permissions: string[]): boolean {
    return permissions.some((permission) => this.hasPermission(permission));
  }
}
