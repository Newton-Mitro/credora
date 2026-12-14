import { Component, computed, effect, inject, signal } from '@angular/core';
import { DecimalPipe } from '@angular/common';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { AppIconComponent, AppIconName } from '../shared/app-icon.component';
import { OrganizationReportSummary, ReportsApiService } from '../reports/reports-api.service';

type DashboardMetricKey =
  | 'branchCount'
  | 'customerCount'
  | 'activeMemberCount'
  | 'depositAccountCount'
  | 'loanApplicationCount'
  | 'employeeCount'
  | 'pendingPayrollRunCount';

interface DashboardAction {
  label: string;
  description: string;
  icon: AppIconName;
  route: string[];
}

@Component({
  selector: 'app-dashboard-page',
  imports: [AppIconComponent, DecimalPipe, RouterLink],
  templateUrl: './dashboard-page.component.html',
})
export class DashboardPageComponent {
  private readonly reportsApi = inject(ReportsApiService);
  protected readonly auth = inject(AuthService);
  private readonly refreshVersion = signal(0);
  private organizationGeneration = 0;

  protected readonly report = signal<OrganizationReportSummary | null>(null);
  protected readonly reportError = signal<string | null>(null);
  protected readonly loading = signal(false);
  protected readonly exporting = signal(false);
  protected readonly refreshedAt = signal<string | null>(null);
  protected readonly canExport = computed(() =>
    this.auth.hasActiveOrganizationPermission('reports.export'),
  );
  protected readonly hasReportAccess = computed(() =>
    Boolean(this.auth.activeOrganizationId()) &&
    this.auth.hasActiveOrganizationPermission('reports.read'),
  );
  protected readonly organizationName = computed(() => {
    const activeId = this.auth.activeOrganizationId();
    return this.auth.currentUser()?.organizations.find((organization) => organization.id === activeId)?.name
      ?? 'Your organization';
  });
  protected readonly welcomeName = computed(() => {
    const displayName = this.auth.currentUser()?.displayName.trim();
    return displayName?.split(/\s+/)[0] || 'there';
  });
  protected readonly today = new Intl.DateTimeFormat(undefined, { dateStyle: 'full' }).format(new Date());

  protected readonly metrics: {
    label: string;
    icon: AppIconName;
    caption: string;
    field: DashboardMetricKey;
  }[] = [
    { label: 'Branches', icon: 'location', caption: 'Service locations', field: 'branchCount' },
    { label: 'Customers', icon: 'addressCard', caption: 'Customer profiles', field: 'customerCount' },
    { label: 'Active members', icon: 'userCheck', caption: 'Current memberships', field: 'activeMemberCount' },
    { label: 'Deposit accounts', icon: 'piggyBank', caption: 'Open accounts', field: 'depositAccountCount' },
    { label: 'Loan applications', icon: 'fileCheck', caption: 'Applications received', field: 'loanApplicationCount' },
    { label: 'Employees', icon: 'peopleGroup', caption: 'Active employees', field: 'employeeCount' },
    { label: 'Pending payroll', icon: 'coins', caption: 'Runs awaiting action', field: 'pendingPayrollRunCount' },
  ];

  protected readonly membershipCoverage = computed(() => {
    const report = this.report();
    if (!report || report.customerCount === 0) return null;
    return (report.activeMemberCount / report.customerCount) * 100;
  });
  protected readonly membershipCoverageWidth = computed(() =>
    Math.min(this.membershipCoverage() ?? 0, 100),
  );
  protected readonly otherCustomerCount = computed(() => {
    const report = this.report();
    return report ? Math.max(0, report.customerCount - report.activeMemberCount) : 0;
  });
  protected readonly membershipDonutDashArray = computed(() => {
    const circumference = 276.46;
    const activeLength = circumference * (this.membershipCoverageWidth() / 100);
    return `${activeLength} ${circumference - activeLength}`;
  });
  protected readonly volumeChart = computed(() => {
    const report = this.report();
    if (!report) return [];

    const values = this.metrics.map((metric) => report[metric.field]);
    const maximum = Math.max(...values, 1);
    const chartBottom = 174;
    const chartHeight = 138;
    const barWidth = 42;

    return this.metrics.map((metric, index) => {
      const value = report[metric.field];
      const height = (value / maximum) * chartHeight;
      const x = 58 + index * 80;
      return {
        label: metric.label,
        value,
        x,
        centerX: x + barWidth / 2,
        y: chartBottom - height,
        height,
      };
    });
  });
  protected readonly volumeChartTicks = computed(() => {
    const report = this.report();
    if (!report) return [];

    const maximum = Math.max(...this.metrics.map((metric) => report[metric.field]), 1);
    const chartBottom = 174;
    const chartHeight = 138;
    return [maximum, maximum / 2, 0].map((value) => ({
      label: this.formatCompactNumber(value),
      y: chartBottom - (value / maximum) * chartHeight,
    }));
  });
  protected readonly quickActions = computed<DashboardAction[]>(() => {
    const actions: DashboardAction[] = [];
    if (this.auth.currentUser()?.isPlatformAdministrator) {
      actions.push({
        label: 'Create organization',
        description: 'Set up a new workspace',
        icon: 'building',
        route: ['/admin/organizations/create'],
      });
    }
    if (this.auth.hasActiveOrganizationPermission('customers.create')) {
      actions.push({
        label: 'Add customer',
        description: 'Create a customer profile',
        icon: 'addressCard',
        route: ['/customers/create'],
      });
    }
    if (this.auth.hasActiveOrganizationPermission('branches.manage')) {
      actions.push({
        label: 'Add branch',
        description: 'Set up a service location',
        icon: 'location',
        route: ['/branches/create'],
      });
    }
    if (this.auth.hasActiveOrganizationPermission('membership.apply')) {
      actions.push({
        label: 'New membership',
        description: 'Start a membership application',
        icon: 'userCheck',
        route: ['/membership-applications/create'],
      });
    }
    if (this.auth.hasActiveOrganizationPermission('loan-applications.create')) {
      actions.push({
        label: 'New loan application',
        description: 'Record a loan request',
        icon: 'fileCheck',
        route: ['/loan-applications/create'],
      });
    }
    if (this.auth.hasActiveOrganizationPermission('organization.staff.manage')) {
      actions.push({
        label: 'Invite staff',
        description: 'Manage roles and access',
        icon: 'users',
        route: ['/admin/staff-access/invitations'],
      });
    }
    return actions;
  });

  constructor() {
    effect((onCleanup) => {
      const organizationId = this.auth.activeOrganizationId();
      this.refreshVersion();
      const generation = ++this.organizationGeneration;
      this.reportError.set(null);
      this.report.set(null);
      this.refreshedAt.set(null);

      if (!organizationId || !this.auth.hasActiveOrganizationPermission('reports.read')) {
        this.loading.set(false);
        return;
      }

      this.loading.set(true);
      const request = this.reportsApi.getOrganizationSummary().subscribe({
        next: (report) => {
          if (generation !== this.organizationGeneration) return;
          this.report.set(report);
          this.refreshedAt.set(new Intl.DateTimeFormat(undefined, {
            hour: 'numeric',
            minute: '2-digit',
          }).format(new Date()));
        },
        error: () => {
          if (generation === this.organizationGeneration) {
            this.reportError.set('Dashboard totals could not be loaded.');
          }
        },
        complete: () => {
          if (generation === this.organizationGeneration) {
            this.loading.set(false);
          }
        },
      });
      request.add(() => this.loading.set(false));
      onCleanup(() => request.unsubscribe());
    });
  }

  protected metricValue(field: DashboardMetricKey): string {
    const value = this.report()?.[field];
    return value === undefined ? '--' : new Intl.NumberFormat().format(value);
  }

  protected formatAmount(value: string): string {
    const amount = Number(value);
    return Number.isFinite(amount)
      ? new Intl.NumberFormat(undefined, { maximumFractionDigits: 4 }).format(amount)
      : value;
  }

  protected formatCompactNumber(value: number): string {
    return new Intl.NumberFormat(undefined, {
      notation: 'compact',
      maximumFractionDigits: 1,
    }).format(value);
  }

  protected ledgerBarWidth(side: 'debits' | 'credits'): number {
    const report = this.report();
    if (!report) return 0;
    const debit = Number(report.postedLedgerDebits);
    const credit = Number(report.postedLedgerCredits);
    const value = side === 'debits' ? debit : credit;
    const maximum = Math.max(debit, credit, 0);
    return Number.isFinite(value) && maximum > 0 ? (value / maximum) * 100 : 0;
  }

  protected exportTrialBalance(): void {
    if (this.exporting()) return;
    const generation = this.organizationGeneration;
    const organizationId = this.auth.activeOrganizationId();
    this.exporting.set(true);
    this.reportsApi.exportTrialBalance('', '')
      .pipe(finalize(() => {
        if (generation === this.organizationGeneration &&
            organizationId === this.auth.activeOrganizationId()) {
          this.exporting.set(false);
        }
      }))
      .subscribe({
        next: (response) => {
          if (generation !== this.organizationGeneration ||
              organizationId !== this.auth.activeOrganizationId()) return;
          if (!response.body) {
            this.reportError.set('The trial balance export was empty. Please try again.');
            return;
          }
          const fileName = response.headers.get('content-disposition')
            ?.match(/filename="?([^";]+)"?/i)?.[1] ?? 'trial-balance.csv';
          const downloadUrl = URL.createObjectURL(response.body);
          const link = document.createElement('a');
          link.href = downloadUrl;
          link.download = fileName;
          document.body.append(link);
          link.click();
          link.remove();
          setTimeout(() => URL.revokeObjectURL(downloadUrl), 1000);
        },
        error: () => {
          if (generation === this.organizationGeneration &&
              organizationId === this.auth.activeOrganizationId()) {
            this.reportError.set('The trial balance export could not be downloaded. Check your access and try again.');
          }
        },
      });
  }

  protected refresh(): void {
    this.refreshVersion.update((version) => version + 1);
  }
}
