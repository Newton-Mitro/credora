import { HttpErrorResponse } from '@angular/common/http';
import { DecimalPipe } from '@angular/common';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { AppIconComponent } from '../shared/app-icon.component';
import { OrganizationReportSummary, ReportsApiService } from './reports-api.service';

interface SummaryMetric {
  label: string;
  value: keyof Pick<
    OrganizationReportSummary,
    | 'branchCount'
    | 'customerCount'
    | 'activeMemberCount'
    | 'depositAccountCount'
    | 'loanApplicationCount'
    | 'employeeCount'
    | 'pendingPayrollRunCount'
  >;
}

@Component({
  selector: 'app-reports-page',
  imports: [AppIconComponent, DecimalPipe, RouterLink],
  templateUrl: './reports-page.component.html',
})
export class ReportsPageComponent {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ReportsApiService);
  private readonly refreshVersion = signal(0);
  private organizationGeneration = 0;

  protected readonly summary = signal<OrganizationReportSummary | null>(null);
  protected readonly loading = signal(false);
  protected readonly exporting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly fromDate = signal('');
  protected readonly toDate = signal('');
  protected readonly exportError = signal<string | null>(null);
  protected readonly activeOrganization = computed(() => {
    const organizationId = this.auth.activeOrganizationId();
    return this.auth.currentUser()?.organizations.find((organization) => organization.id === organizationId) ?? null;
  });
  protected readonly hasReportAccess = computed(() =>
    Boolean(this.auth.activeOrganizationId()) &&
    this.auth.hasActiveOrganizationPermission('reports.read'),
  );
  protected readonly canExport = computed(() =>
    this.auth.hasActiveOrganizationPermission('reports.export'),
  );
  protected readonly hasAccountingReportAccess = computed(() =>
    [
      'accounting.journal-vouchers.read',
      'accounting.journal-vouchers.manage',
      'accounting.journal-vouchers.post',
    ].some((permission) => this.auth.hasActiveOrganizationPermission(permission)),
  );
  protected readonly invalidExportDates = computed(() =>
    Boolean(this.fromDate() && this.toDate() && this.fromDate() > this.toDate()),
  );
  protected readonly membershipCoverage = computed(() => {
    const data = this.summary();
    if (!data || data.customerCount === 0) return null;
    return Math.min((data.activeMemberCount / data.customerCount) * 100, 100);
  });
  protected readonly membershipDonutDashArray = computed(() => {
    const circumference = 276.46;
    const activeLength = circumference * ((this.membershipCoverage() ?? 0) / 100);
    return `${activeLength} ${circumference - activeLength}`;
  });
  protected readonly otherCustomerCount = computed(() => {
    const data = this.summary();
    return data ? Math.max(0, data.customerCount - data.activeMemberCount) : 0;
  });
  protected readonly volumeChart = computed(() => {
    const data = this.summary();
    if (!data) return [];
    const values = this.metrics.map((metric) => data[metric.value]);
    const maximum = Math.max(...values, 1);
    return this.metrics.map((metric, index) => ({
      label: metric.label,
      value: data[metric.value],
      width: (data[metric.value] / maximum) * 100,
      maximum,
    }));
  });
  protected readonly metrics: SummaryMetric[] = [
    { label: 'Branches', value: 'branchCount' },
    { label: 'Customers', value: 'customerCount' },
    { label: 'Active members', value: 'activeMemberCount' },
    { label: 'Deposit accounts', value: 'depositAccountCount' },
    { label: 'Loan applications', value: 'loanApplicationCount' },
    { label: 'Employees', value: 'employeeCount' },
    { label: 'Pending payroll', value: 'pendingPayrollRunCount' },
  ];

  constructor() {
    effect((onCleanup) => {
      const organizationId = this.auth.activeOrganizationId();
      this.refreshVersion();
      const generation = ++this.organizationGeneration;
      this.summary.set(null);
      this.errorMessage.set(null);
      if (!organizationId || !this.auth.hasActiveOrganizationPermission('reports.read')) {
        this.loading.set(false);
        return;
      }

      this.loading.set(true);
      const request = this.api.getOrganizationSummary()
        .pipe(finalize(() => {
          if (generation === this.organizationGeneration) {
            this.loading.set(false);
          }
        }))
        .subscribe({
          next: (summary) => {
            if (generation === this.organizationGeneration) {
              this.summary.set(summary);
            }
          },
          error: (error: unknown) => {
            if (generation === this.organizationGeneration) {
              this.errorMessage.set(this.describeError(error));
            }
          },
        });
      onCleanup(() => request.unsubscribe());
    });
  }

  protected metricValue(key: SummaryMetric['value']): string {
    const value = this.summary()?.[key];
    return value === undefined ? '--' : new Intl.NumberFormat().format(value);
  }

  protected formatAmount(value: string): string {
    const amount = Number(value);
    return Number.isFinite(amount)
      ? new Intl.NumberFormat(undefined, { maximumFractionDigits: 4 }).format(amount)
      : value;
  }

  protected ledgerBarWidth(data: OrganizationReportSummary, side: 'debits' | 'credits'): number {
    const debit = Number(data.postedLedgerDebits);
    const credit = Number(data.postedLedgerCredits);
    const value = side === 'debits' ? debit : credit;
    const maximum = Math.max(debit, credit, 0);
    return Number.isFinite(value) && maximum > 0 ? (value / maximum) * 100 : 0;
  }

  protected refresh(): void {
    this.refreshVersion.update((version) => version + 1);
  }

  protected updateFromDate(event: Event): void {
    this.fromDate.set((event.target as HTMLInputElement).value);
  }

  protected updateToDate(event: Event): void {
    this.toDate.set((event.target as HTMLInputElement).value);
  }

  protected exportTrialBalance(): void {
    this.exportError.set(null);
    if (this.invalidExportDates() || this.exporting()) {
      if (this.invalidExportDates()) {
        this.exportError.set('The start date must be on or before the end date.');
      }
      return;
    }

    const generation = this.organizationGeneration;
    const organizationId = this.auth.activeOrganizationId();
    this.exporting.set(true);
    this.api.exportTrialBalance(this.fromDate(), this.toDate())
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
            this.exportError.set('The trial balance export was empty. Please try again.');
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
            this.exportError.set('The trial balance export could not be downloaded. Check your access and try again.');
          }
        },
      });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse && typeof error.error === 'string') {
      return error.error;
    }
    return 'The organization report summary could not be loaded.';
  }
}
