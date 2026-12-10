import { DOCUMENT } from '@angular/common';
import { Component, HostListener, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { NavigationEnd, Router, RouterLink, RouterLinkActive } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import { AppIconComponent } from '../shared/app-icon.component';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { AuthService } from '../auth/auth.service';
import { ThemeService } from '../theme/theme.service';

@Component({
  selector: 'app-admin-layout',
  imports: [FormsModule, RouterLink, RouterLinkActive, AppIconComponent, SelectFieldComponent],
  templateUrl: './admin-layout.component.html',
})
export class AdminLayoutComponent {
  private readonly document = inject(DOCUMENT);
  private readonly router = inject(Router);
  protected readonly theme = inject(ThemeService);
  protected readonly auth = inject(AuthService);
  protected readonly title = 'Credora';
  protected readonly pageTitle = signal('Dashboard');
  protected readonly mobileMenuOpen = signal(false);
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
        this.hasActiveOrganizationPermission('branches.teller-cash-transactions.record') ||
        this.hasActiveOrganizationPermission('branches.teller-cash-transactions.approve')
      );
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

  protected openMobileMenu(): void {
    this.mobileMenuOpen.set(true);
    queueMicrotask(() => this.document.querySelector<HTMLElement>('#admin-sidebar a')?.focus());
  }

  protected closeMobileMenu(): void {
    this.mobileMenuOpen.set(false);
    queueMicrotask(() => this.document.getElementById('mobile-menu-trigger')?.focus());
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
    const route = url.split(/[?#]/, 1)[0];
    const page = [
      { path: '/customers', title: 'Customers', createTitle: 'Create customer' },
      { path: '/membership-applications', title: 'Membership applications', createTitle: 'New membership application' },
      { path: '/members', title: 'Members' },
      { path: '/branches/business-days', title: 'Business days' },
      { path: '/branches/teller-sessions', title: 'Teller sessions' },
      { path: '/branches', title: 'Branches', createTitle: 'Create branch' },
      { path: '/share-products', title: 'Share products', createTitle: 'Create share product', editTitle: 'Edit share product' },
      { path: '/deposit-products', title: 'Deposit products', createTitle: 'Create deposit product', editTitle: 'Edit deposit product' },
      { path: '/deposit-accounts', title: 'Deposit accounts', createTitle: 'Open deposit account' },
      { path: '/loan-products', title: 'Loan products', createTitle: 'Create loan product', editTitle: 'Edit loan product' },
      { path: '/loan-applications', title: 'Loan applications', createTitle: 'Create loan application', editTitle: 'Edit loan application' },
      { path: '/accounting/chart-of-accounts', title: 'Chart of accounts' },
      { path: '/accounting/journal-vouchers', title: 'Journal vouchers' },
      { path: '/accounting/general-ledger', title: 'General ledger' },
      { path: '/accounting/trial-balance', title: 'Trial balance' },
      { path: '/accounting/financial-statements', title: 'Financial statements' },
      { path: '/accounting/account-balances', title: 'Account balances' },
      { path: '/accounting/periods', title: 'Accounting periods' },
      { path: '/account/security', title: 'Security' },
      { path: '/admin/organizations', title: 'Organizations', createTitle: 'Create organization' },
      { path: '/admin/staff-access', title: 'Staff & access', createTitle: 'Create role' },
      { path: '/admin/invitations', title: 'Staff & access' },
    ].find((item) => route.startsWith(item.path));

    const isCustomerProfile = /^\/customers\/[^/]+(?:\/edit)?$/.test(route);
    const title = route.endsWith('/create')
      ? page?.createTitle ?? 'Create'
      : isCustomerProfile
        ? 'Customer profile'
      : route.endsWith('/edit')
        ? page?.editTitle ?? 'Edit'
        : page?.title ?? 'Dashboard';
    this.pageTitle.set(title);
  }

  @HostListener('document:keydown.escape')
  protected closeOnEscape(): void {
    if (this.mobileMenuOpen()) this.closeMobileMenu();
  }

  @HostListener('window:resize')
  protected closeWhenDesktop(): void {
    if ((this.document.defaultView?.innerWidth ?? 0) > 900) {
      this.mobileMenuOpen.set(false);
    }
  }
}
