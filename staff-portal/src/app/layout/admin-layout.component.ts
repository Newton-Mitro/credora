import { DOCUMENT } from '@angular/common';
import { Component, HostListener, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { NavigationEnd, Router } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import { AppIconComponent, AppIconName } from '../shared/app-icon.component';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { AuthService } from '../auth/auth.service';
import { ThemeService } from '../theme/theme.service';
import { SidebarNavLinkComponent } from './sidebar-nav-link.component';

@Component({
  selector: 'app-admin-layout',
  imports: [FormsModule, AppIconComponent, SelectFieldComponent, SidebarNavLinkComponent],
  templateUrl: './admin-layout.component.html',
})
export class AdminLayoutComponent {
  private readonly document = inject(DOCUMENT);
  private readonly router = inject(Router);
  protected readonly theme = inject(ThemeService);
  protected readonly auth = inject(AuthService);
  protected readonly title = 'Credora';
  protected readonly pageTitle = signal('Dashboard');
  protected readonly pageIcon = signal<AppIconName>('house');
  private readonly activePath = signal('/');
  protected readonly mobileMenuOpen = signal(false);
  protected readonly mobileMenuClosing = signal(false);
  private sidebarCloseTimeout: number | undefined;
  protected readonly userInitials = computed(() => {
    const name = this.auth.currentUser()?.displayName.trim() ?? '';
    return name.split(/\s+/).filter(Boolean).slice(0, 2).map((part) => part[0]).join('').toUpperCase() || 'U';
  });
  protected readonly activeRoleName = computed(() => {
    const activeId = this.auth.activeOrganizationId();
    const roleCode = this.auth.currentUser()?.organizations.find((organization) => organization.id === activeId)?.roleCode;
    return roleCode?.replaceAll('_', ' ') ?? (this.auth.currentUser()?.isPlatformAdministrator ? 'Platform administrator' : 'Staff member');
  });
  protected readonly activeOrganizationName = computed(() => {
    const activeId = this.auth.activeOrganizationId();
    return this.auth.currentUser()?.organizations.find((organization) => organization.id === activeId)?.name
      ?? 'Platform workspace';
  });
  protected readonly organizationOptions = computed(() =>
    (this.auth.currentUser()?.organizations ?? []).map((organization) => ({
      value: organization.id,
      label: organization.name,
    })),
  );

  constructor() {
    this.updatePageTitle(this.router.url);
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe((event) => this.updatePageTitle(event.urlAfterRedirects));
  }

  protected hasActiveOrganizationPermission(permission: string): boolean {
    return this.auth.hasActiveOrganizationPermission(permission);
  }

  protected hasMembershipApplicationAccess(): boolean {
    return this.hasActiveOrganizationPermission('membership.read') ||
      this.hasActiveOrganizationPermission('membership.apply') ||
      this.hasActiveOrganizationPermission('membership.review');
  }

  protected hasMemberAccess(): boolean {
    return this.hasActiveOrganizationPermission('members.read') ||
      this.hasActiveOrganizationPermission('members.manage');
  }

  protected hasShareProductAccess(): boolean {
    return this.hasActiveOrganizationPermission('share-products.read') ||
      this.hasActiveOrganizationPermission('share-products.manage');
  }

  protected hasDepositProductAccess(): boolean {
    return this.hasActiveOrganizationPermission('deposit-products.read') ||
      this.hasActiveOrganizationPermission('deposit-products.manage');
  }

  protected hasDepositAccountAccess(): boolean {
    return this.hasActiveOrganizationPermission('deposit-accounts.read') &&
      this.hasActiveOrganizationPermission('customers.read');
  }

  protected hasLoanProductAccess(): boolean {
    return this.hasActiveOrganizationPermission('loan-products.read') ||
      this.hasActiveOrganizationPermission('loan-products.manage');
  }

  protected hasLoanApplicationAccess(): boolean {
    return this.hasActiveOrganizationPermission('loan-applications.read') ||
      this.hasActiveOrganizationPermission('loan-applications.create') ||
      this.hasActiveOrganizationPermission('loan-applications.submit') ||
      this.hasActiveOrganizationPermission('loan-applications.assess') ||
      this.hasActiveOrganizationPermission('loan-applications.approve') ||
      this.hasActiveOrganizationPermission('loan-applications.security-capture') ||
      this.hasActiveOrganizationPermission('loan-applications.sanction') ||
      this.hasActiveOrganizationPermission('loan-applications.record-disbursement') ||
      this.hasActiveOrganizationPermission('loan-applications.record-repayment-schedule') ||
      this.hasActiveOrganizationPermission('loan-applications.record-repayment') ||
      this.hasActiveOrganizationPermission('loan-applications.confirm-repayment') ||
      this.hasActiveOrganizationPermission('loan-applications.record-restructuring-request') ||
      this.hasActiveOrganizationPermission('loan-applications.assess-restructuring-request');
  }

  protected hasBranchBusinessDayAccess(): boolean {
    return this.hasActiveOrganizationPermission('branches.read') &&
      (
        this.hasActiveOrganizationPermission('branches.business-days.read') ||
        this.hasActiveOrganizationPermission('branches.business-days.open') ||
        this.hasActiveOrganizationPermission('branches.business-days.close')
      );
  }

  protected hasTellerSessionAccess(): boolean {
    return this.hasActiveOrganizationPermission('branches.read') &&
      (
        this.hasActiveOrganizationPermission('branches.teller-sessions.read') ||
        this.hasActiveOrganizationPermission('branches.teller-sessions.open') ||
        this.hasActiveOrganizationPermission('branches.teller-sessions.close') ||
        this.hasActiveOrganizationPermission('branches.teller-sessions.transfer')
      );
  }

  protected hasTellerTransferAccess(): boolean {
    return this.hasTellerSessionAccess();
  }

  protected hasTellerCashTransactionAccess(): boolean {
    const canReadDepositAccounts = this.hasActiveOrganizationPermission('deposit-accounts.read') &&
      this.hasActiveOrganizationPermission('customers.read') &&
      (
        this.hasActiveOrganizationPermission('deposit-products.read') ||
        this.hasActiveOrganizationPermission('deposit-products.manage')
      );
    const canUseTellerSessions =
      this.hasActiveOrganizationPermission('branches.teller-sessions.read') ||
      this.hasActiveOrganizationPermission('branches.teller-sessions.open');
    const canAccessCashTransactions =
      this.hasActiveOrganizationPermission('branches.teller-cash-transactions.record') ||
      this.hasActiveOrganizationPermission('branches.teller-cash-transactions.approve');
    return this.hasActiveOrganizationPermission('branches.read') &&
      canReadDepositAccounts &&
      canUseTellerSessions &&
      canAccessCashTransactions;
  }

  protected hasChartOfAccountsAccess(): boolean {
    return this.hasActiveOrganizationPermission('accounting.chart-of-accounts.read') ||
      this.hasActiveOrganizationPermission('accounting.chart-of-accounts.manage');
  }

  protected hasJournalVoucherAccess(): boolean {
    const canManage = this.hasActiveOrganizationPermission('accounting.journal-vouchers.manage');
    const canReadChart = this.hasChartOfAccountsAccess();
    return this.hasActiveOrganizationPermission('accounting.journal-vouchers.read') ||
      this.hasActiveOrganizationPermission('accounting.journal-vouchers.post') ||
      (canManage && canReadChart);
  }

  protected hasAccountingPeriodAccess(): boolean {
    return this.hasActiveOrganizationPermission('accounting.periods.read') ||
      this.hasActiveOrganizationPermission('accounting.periods.manage') ||
      this.hasActiveOrganizationPermission('accounting.periods.close');
  }

  protected hasInventoryAccess(): boolean {
    return this.hasActiveOrganizationPermission('inventory.read') ||
      this.hasActiveOrganizationPermission('inventory.manage');
  }

  protected hasHREmployeeAccess(): boolean {
    return this.hasActiveOrganizationPermission('hr.read') ||
      this.hasActiveOrganizationPermission('hr.manage');
  }

  protected hasPayrollAccess(): boolean {
    return this.hasHREmployeeAccess() ||
      this.hasActiveOrganizationPermission('hr.payroll.manage') ||
      this.hasActiveOrganizationPermission('hr.payroll.approve');
  }

  protected hasNotificationsAccess(): boolean {
    return this.hasActiveOrganizationPermission('notifications.read') ||
      this.hasActiveOrganizationPermission('notifications.manage');
  }

  protected hasStaffAccessManagement(): boolean {
    return this.auth.currentUser()?.isPlatformAdministrator === true ||
      this.hasActiveOrganizationPermission('organization.staff.manage');
  }

  protected isSidebarRouteActive(
    item:
      | 'dashboard'
      | 'reports'
      | 'audit'
      | 'organizations'
      | 'branches'
      | 'business-days'
      | 'teller-sessions'
      | 'teller-transfers'
      | 'teller-cash-transactions'
      | 'customers'
      | 'membership-applications'
      | 'members'
      | 'share-products'
      | 'deposit-products'
      | 'deposit-accounts'
      | 'loan-products'
      | 'loan-applications'
      | 'chart-of-accounts'
      | 'journal-vouchers'
      | 'general-ledger'
      | 'trial-balance'
      | 'financial-statements'
      | 'account-balances'
      | 'accounting-periods'
      | 'inventory'
      | 'inventory-suppliers'
      | 'inventory-locations'
      | 'inventory-items'
      | 'hr'
      | 'hr-employees'
      | 'hr-payroll'
      | 'notification-templates'
      | 'notification-delivery'
      | 'staff-invitations'
      | 'staff-roles'
      | 'staff-assignments'
      | 'profile'
      | 'security',
  ): boolean {
    const path = this.activePath();
    switch (item) {
      case 'dashboard':
        return path === '/';
      case 'reports':
        return path === '/reports';
      case 'audit':
        return path === '/audit';
      case 'organizations':
        return this.matchesResourceRoute(path, '/admin/organizations');
      case 'branches':
        return path !== '/branches/business-days' &&
          path !== '/branches/teller-sessions' &&
          path !== '/branches/teller-transfers' &&
          path !== '/branches/teller-cash-transactions' &&
          this.matchesResourceRoute(path, '/branches');
      case 'business-days':
        return this.matchesResourceRoute(path, '/branches/business-days');
      case 'teller-sessions':
        return this.matchesResourceRoute(path, '/branches/teller-sessions');
      case 'teller-transfers':
        return this.matchesResourceRoute(path, '/branches/teller-transfers');
      case 'teller-cash-transactions':
        return this.matchesResourceRoute(path, '/branches/teller-cash-transactions');
      case 'staff-invitations':
        return path === '/admin/staff-access/invitations';
      case 'staff-roles':
        return path === '/admin/staff-access/roles' || path === '/admin/staff-access/create';
      case 'staff-assignments':
        return path === '/admin/staff-access/assignments';
      case 'customers':
        return this.matchesResourceRoute(path, '/customers');
      case 'membership-applications':
        return this.matchesResourceRoute(path, '/membership-applications');
      case 'members':
        return this.matchesResourceRoute(path, '/members') ||
          /^\/members\/[^/]+\/certificate$/.test(path);
      case 'share-products':
        return this.matchesResourceRoute(path, '/share-products');
      case 'deposit-products':
        return this.matchesResourceRoute(path, '/deposit-products');
      case 'deposit-accounts':
        return this.matchesResourceRoute(path, '/deposit-accounts');
      case 'loan-products':
        return this.matchesResourceRoute(path, '/loan-products');
      case 'loan-applications':
        return this.matchesResourceRoute(path, '/loan-applications');
      case 'chart-of-accounts':
        return path === '/accounting/chart-of-accounts';
      case 'journal-vouchers':
        return this.matchesResourceRoute(path, '/accounting/journal-vouchers');
      case 'general-ledger':
        return path === '/accounting/general-ledger';
      case 'trial-balance':
        return path === '/accounting/trial-balance';
      case 'financial-statements':
        return path === '/accounting/financial-statements';
      case 'account-balances':
        return path === '/accounting/account-balances';
      case 'accounting-periods':
        return this.matchesResourceRoute(path, '/accounting/periods');
      case 'inventory':
        return path === '/inventory';
      case 'inventory-suppliers':
        return this.matchesResourceRoute(path, '/inventory/suppliers');
      case 'inventory-locations':
        return this.matchesResourceRoute(path, '/inventory/locations');
      case 'inventory-items':
        return this.matchesResourceRoute(path, '/inventory/items');
      case 'hr':
        return path === '/hr';
      case 'hr-employees':
        return this.matchesResourceRoute(path, '/hr/employees');
      case 'hr-payroll':
        return path === '/hr/payroll';
      case 'notification-templates':
        return this.matchesResourceRoute(path, '/notifications/templates');
      case 'notification-delivery':
        return this.matchesResourceRoute(path, '/notifications/delivery');
      case 'profile':
        return path === '/account/profile';
      case 'security':
        return path === '/account/security';
    }
    return false;
  }

  protected openMobileMenu(): void {
    this.cancelSidebarCloseTimeout();
    this.mobileMenuClosing.set(false);
    this.mobileMenuOpen.set(true);
    queueMicrotask(() => this.document.querySelector<HTMLElement>('#admin-sidebar a')?.focus());
  }

  protected closeMobileMenu(): void {
    if (!this.mobileMenuOpen()) return;
    this.mobileMenuClosing.set(true);
    this.mobileMenuOpen.set(false);
    this.cancelSidebarCloseTimeout();
    this.sidebarCloseTimeout = this.document.defaultView?.setTimeout(() => this.finishMobileMenuClose(), 350);
    queueMicrotask(() => this.document.getElementById('mobile-menu-trigger')?.focus());
  }

  protected finishMobileMenuClose(event?: TransitionEvent): void {
    if (
      !this.mobileMenuClosing() ||
      (event &&
        (
          event.target !== event.currentTarget ||
          !['transform', 'translate'].includes(event.propertyName)
        ))
    ) {
      return;
    }

    this.mobileMenuClosing.set(false);
    this.cancelSidebarCloseTimeout();
  }

  private cancelSidebarCloseTimeout(): void {
    if (this.sidebarCloseTimeout === undefined) return;
    this.document.defaultView?.clearTimeout(this.sidebarCloseTimeout);
    this.sidebarCloseTimeout = undefined;
  }

  protected changeOrganization(organizationId: string): void {
    if (organizationId) this.auth.selectOrganization(organizationId);
  }

  protected signOut(): void {
    this.auth.logout().subscribe({
      next: () => void this.router.navigateByUrl('/login'),
      error: () => void this.router.navigateByUrl('/login'),
    });
  }

  private updatePageTitle(url: string): void {
    const route = url.split(/[?#]/, 1)[0].replace(/\/+$/, '') || '/';
    this.activePath.set(route);
    const pages: {
      path: string;
      title: string;
      icon: AppIconName;
      createTitle?: string;
      editTitle?: string;
    }[] = [
      { path: '/customers', title: 'Customers', icon: 'addressCard', createTitle: 'Create customer' },
      { path: '/membership-applications', title: 'Membership applications', icon: 'fileCheck', createTitle: 'New membership application' },
      { path: '/members', title: 'Members', icon: 'userCheck' },
      {
        path: '/branches/business-days',
        title: 'Business days',
        icon: 'calendar',
        createTitle: 'Open business day',
      },
      { path: '/branches/teller-transfers', title: 'Cash transfers', icon: 'moneyTransfer' },
      { path: '/branches/teller-cash-transactions', title: 'Cash transactions', icon: 'moneyTransfer' },
      {
        path: '/branches/teller-sessions',
        title: 'Teller sessions',
        icon: 'moneyTransfer',
        createTitle: 'Open teller session',
      },
      { path: '/branches', title: 'Branches', icon: 'location', createTitle: 'Create branch' },
      { path: '/share-products', title: 'Share products', icon: 'coins', createTitle: 'Create share product', editTitle: 'Edit share product' },
      { path: '/deposit-products', title: 'Deposit products', icon: 'piggyBank', createTitle: 'Create deposit product', editTitle: 'Edit deposit product' },
      { path: '/deposit-accounts', title: 'Deposit accounts', icon: 'wallet', createTitle: 'Open deposit account' },
      { path: '/loan-products', title: 'Loan products', icon: 'moneyWave', createTitle: 'Create loan product', editTitle: 'Edit loan product' },
      { path: '/loan-applications', title: 'Loan applications', icon: 'fileCheck', createTitle: 'Create loan application', editTitle: 'Edit loan application' },
      { path: '/accounting/chart-of-accounts', title: 'Chart of accounts', icon: 'bookOpen' },
      {
        path: '/accounting/journal-vouchers',
        title: 'Journal vouchers',
        icon: 'fileCheck',
        createTitle: 'Create journal voucher',
        editTitle: 'Edit journal voucher',
      },
      { path: '/accounting/general-ledger', title: 'General ledger', icon: 'chartLine' },
      { path: '/accounting/trial-balance', title: 'Trial balance', icon: 'scale' },
      { path: '/accounting/financial-statements', title: 'Financial statements', icon: 'chartColumn' },
      { path: '/accounting/account-balances', title: 'Account balances', icon: 'wallet' },
      {
        path: '/accounting/periods',
        title: 'Accounting periods',
        icon: 'clock',
        createTitle: 'Create accounting period',
      },
      {
        path: '/inventory/suppliers',
        title: 'Suppliers',
        icon: 'boxes',
        createTitle: 'Create supplier',
      },
      {
        path: '/inventory/locations',
        title: 'Inventory locations',
        icon: 'location',
        createTitle: 'Create stock location',
      },
      {
        path: '/inventory/items',
        title: 'Inventory items',
        icon: 'boxes',
        createTitle: 'Create inventory item',
      },
      { path: '/inventory', title: 'Inventory & procurement', icon: 'boxes' },
      {
        path: '/hr/employees',
        title: 'Employees',
        icon: 'peopleGroup',
        createTitle: 'Create employee',
      },
      { path: '/hr/payroll', title: 'Payroll', icon: 'moneyTransfer' },
      { path: '/hr', title: 'HR & payroll', icon: 'peopleGroup' },
      {
        path: '/notifications/templates',
        title: 'Notification templates',
        icon: 'bell',
        createTitle: 'Create notification template',
      },
      {
        path: '/notifications/delivery',
        title: 'Delivery log',
        icon: 'bell',
        createTitle: 'Queue notification',
      },
      { path: '/reports', title: 'Reports', icon: 'chartColumn' },
      { path: '/audit', title: 'Audit log', icon: 'clock' },
      { path: '/account/profile', title: 'My profile', icon: 'addressCard' },
      { path: '/account/security', title: 'Security', icon: 'lock' },
      { path: '/admin/organizations', title: 'Organizations', icon: 'building', createTitle: 'Create organization' },
      {
        path: '/admin/staff-access/invitations',
        title: this.auth.currentUser()?.isPlatformAdministrator ? 'Invite organization owner' : 'Staff invitations',
        icon: 'users',
      },
      { path: '/admin/staff-access/roles', title: 'Staff roles', icon: 'users' },
      { path: '/admin/staff-access/assignments', title: 'Staff assignments', icon: 'users' },
      { path: '/admin/staff-access', title: 'Staff & access', icon: 'users', createTitle: 'Create role' },
      { path: '/admin/invitations', title: 'Staff & access', icon: 'users' },
    ];
    const page = pages.find((item) => route.startsWith(item.path));

    const isCustomerProfile = /^\/customers\/[^/]+(?:\/edit)?$/.test(route);
    const isLoanApplicationDetail = /^\/loan-applications\/[^/]+$/.test(route) &&
      route !== '/loan-applications/index' &&
      route !== '/loan-applications/create';
    const title = route.endsWith('/create')
      ? page?.createTitle ?? 'Create'
      : isCustomerProfile
        ? 'Customer profile'
      : isLoanApplicationDetail
        ? 'Loan application detail'
      : route.endsWith('/edit')
        ? page?.editTitle ?? 'Edit'
        : page?.title ?? 'Dashboard';
    this.pageTitle.set(title);
    this.pageIcon.set(isCustomerProfile ? 'addressCard' : page?.icon ?? 'house');
  }

  private matchesResourceRoute(path: string, base: string): boolean {
    return path === base ||
      path === `${base}/index` ||
      path === `${base}/create` ||
      new RegExp(`^${base}/[^/]+(?:/edit)?$`).test(path);
  }

  @HostListener('document:keydown.escape')
  protected closeOnEscape(): void {
    if (this.mobileMenuOpen()) this.closeMobileMenu();
  }

  @HostListener('window:resize')
  protected closeWhenDesktop(): void {
    if ((this.document.defaultView?.innerWidth ?? 0) > 900) {
      this.mobileMenuOpen.set(false);
      this.mobileMenuClosing.set(false);
      this.cancelSidebarCloseTimeout();
    }
  }
}
