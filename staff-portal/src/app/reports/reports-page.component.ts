import { HttpErrorResponse } from '@angular/common/http';
import { DecimalPipe } from '@angular/common';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { AppIconComponent } from '../shared/app-icon.component';
import { SelectFieldComponent, SelectFieldOption } from '../shared/forms/select-field.component';
import {
  BranchReportOption,
  BranchReportSummary,
  LoanPortfolioReport,
  LoanArrearsTrend,
  OrganizationReportSummary,
  ReportsApiService,
} from './reports-api.service';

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
  imports: [AppIconComponent, DecimalPipe, FormsModule, RouterLink, SelectFieldComponent],
  templateUrl: './reports-page.component.html',
})
export class ReportsPageComponent {
  protected readonly auth = inject(AuthService);
  private readonly api = inject(ReportsApiService);
  private readonly refreshVersion = signal(0);
  private organizationGeneration = 0;
  private branchListGeneration = 0;
  private branchSummaryGeneration = 0;
  private loanPortfolioGeneration = 0;
  private loanArrearsTrendGeneration = 0;

  protected readonly summary = signal<OrganizationReportSummary | null>(null);
  protected readonly branches = signal<BranchReportOption[]>([]);
  protected readonly selectedBranchId = signal(this.auth.activeOrganizationBranchId() ?? '');
  protected readonly branchSummary = signal<BranchReportSummary | null>(null);
  protected readonly loanPortfolio = signal<LoanPortfolioReport | null>(null);
  protected readonly loanPortfolioLoading = signal(false);
  protected readonly loanAsOfDate = signal('');
  protected readonly exportingLoanPortfolio = signal(false);
  protected readonly exportingArrearsTrend = signal(false);
  protected readonly arrearsTrend = signal<LoanArrearsTrend | null>(null);
  protected readonly arrearsTrendLoading = signal(false);
  protected readonly arrearsFromDate = signal('');
  protected readonly arrearsToDate = signal('');
  protected readonly loading = signal(false);
  protected readonly branchListLoading = signal(false);
  protected readonly branchLoading = signal(false);
  protected readonly exporting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly fromDate = signal('');
  protected readonly toDate = signal('');
  protected readonly exportError = signal<string | null>(null);
  protected readonly branchOptions = computed<readonly SelectFieldOption[]>(() =>
    [
      { value: '', label: 'All branches' },
      ...this.branches().map((branch) => ({
        value: branch.id,
        label: `${branch.name} (${branch.code})`,
      })),
    ],
  );
  protected readonly activeOrganization = computed(() => {
    const organizationId = this.auth.activeOrganizationId();
    const branchId = this.selectedBranchId();
    return this.auth.currentUser()?.organizations.find((organization) => organization.id === organizationId) ?? null;
  });
  protected readonly hasReportAccess = computed(() =>
    Boolean(this.auth.activeOrganizationId()) &&
    this.auth.hasActiveOrganizationPermission('reports.read'),
  );
  protected readonly hasBranchReportAccess = computed(() =>
    Boolean(this.auth.activeOrganizationBranchId()) ||
    this.auth.hasActiveOrganizationPermission('branches.manage'),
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
      const branchId = this.selectedBranchId();
      this.refreshVersion();
      const generation = ++this.organizationGeneration;
      this.summary.set(null);
      this.errorMessage.set(null);
      if (!organizationId || !this.auth.hasActiveOrganizationPermission('reports.read')) {
        this.loading.set(false);
        return;
      }

      this.loading.set(true);
      const request = this.api.getOrganizationSummary(
        branchId,
        this.auth.hasActiveOrganizationPermission('branches.manage') && !branchId,
      )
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

    effect((onCleanup) => {
      const organizationId = this.auth.activeOrganizationId();
      this.refreshVersion();
      const generation = ++this.branchListGeneration;
      this.branches.set([]);
      this.selectedBranchId.set(this.auth.activeOrganizationBranchId() ?? '');
      this.branchSummary.set(null);
      if (!organizationId ||
          !this.auth.hasActiveOrganizationPermission('reports.read') ||
          !this.hasBranchReportAccess()) {
        this.branchListLoading.set(false);
        return;
      }

      this.branchListLoading.set(true);
      const request = this.api.listBranches()
        .pipe(finalize(() => {
          if (generation === this.branchListGeneration) {
            this.branchListLoading.set(false);
          }
        }))
        .subscribe({
          next: (branches) => {
            if (generation !== this.branchListGeneration) return;
            this.branches.set(branches);
            this.selectedBranchId.set(this.auth.activeOrganizationBranchId() ?? '');
          },
          error: (error: unknown) => {
            if (generation === this.branchListGeneration) {
              this.errorMessage.set(this.describeError(error));
            }
          },
        });
      onCleanup(() => request.unsubscribe());
    });

    effect((onCleanup) => {
      const organizationId = this.auth.activeOrganizationId();
      const branchId = this.selectedBranchId();
      this.refreshVersion();
      const generation = ++this.branchSummaryGeneration;
      this.branchSummary.set(null);
      if (!organizationId ||
          !this.auth.hasActiveOrganizationPermission('reports.read') ||
          !this.hasBranchReportAccess()) {
        this.branchLoading.set(false);
        return;
      }

      this.branchLoading.set(true);
      const request = (branchId
        ? this.api.getBranchSummary(branchId)
        : this.api.getAllBranchesSummary())
        .pipe(finalize(() => {
          if (generation === this.branchSummaryGeneration) {
            this.branchLoading.set(false);
          }
        }))
        .subscribe({
          next: (summary) => {
            if (generation === this.branchSummaryGeneration) {
              this.branchSummary.set(summary);
            }
          },
          error: (error: unknown) => {
            if (generation === this.branchSummaryGeneration) {
              this.errorMessage.set(this.describeError(error));
            }
          },
        });
      onCleanup(() => request.unsubscribe());
    });

    effect((onCleanup) => {
      const organizationId = this.auth.activeOrganizationId();
      const branchId = this.selectedBranchId();
      const asOfDate = this.loanAsOfDate();
      this.refreshVersion();
      const generation = ++this.loanPortfolioGeneration;
      this.loanPortfolio.set(null);
      if (!organizationId ||
          !this.auth.hasActiveOrganizationPermission('reports.read')) {
        this.loanPortfolioLoading.set(false);
        return;
      }

      this.loanPortfolioLoading.set(true);
      const request = this.api.getLoanPortfolio(
        branchId,
        this.auth.hasActiveOrganizationPermission('branches.manage') && !branchId,
        asOfDate,
      )
        .pipe(finalize(() => {
          if (generation === this.loanPortfolioGeneration) {
            this.loanPortfolioLoading.set(false);
          }
        }))
        .subscribe({
          next: (report) => {
            if (generation === this.loanPortfolioGeneration) {
              this.loanPortfolio.set(report);
            }
          },
          error: (error: unknown) => {
            if (generation === this.loanPortfolioGeneration) {
              this.errorMessage.set(this.describeError(error));
            }
          },
        });
      onCleanup(() => request.unsubscribe());
    });

    effect((onCleanup) => {
      const organizationId = this.auth.activeOrganizationId();
      const branchId = this.selectedBranchId();
      const fromDate = this.arrearsFromDate();
      const toDate = this.arrearsToDate();
      this.refreshVersion();
      const generation = ++this.loanArrearsTrendGeneration;
      this.arrearsTrend.set(null);
      if (!organizationId ||
          !this.auth.hasActiveOrganizationPermission('reports.read')) {
        this.arrearsTrendLoading.set(false);
        return;
      }

      this.arrearsTrendLoading.set(true);
      const request = this.api.getLoanArrearsTrend(
        branchId,
        this.auth.hasActiveOrganizationPermission('branches.manage') && !branchId,
        fromDate,
        toDate,
      )
        .pipe(finalize(() => {
          if (generation === this.loanArrearsTrendGeneration) {
            this.arrearsTrendLoading.set(false);
          }
        }))
        .subscribe({
          next: (trend) => {
            if (generation === this.loanArrearsTrendGeneration) {
              this.arrearsTrend.set(trend);
            }
          },
          error: (error: unknown) => {
            if (generation === this.loanArrearsTrendGeneration) {
              this.errorMessage.set(this.describeError(error));
            }
          },
        });
      onCleanup(() => request.unsubscribe());
    });
  }

  protected selectBranch(branchId: string): void {
    this.selectedBranchId.set(branchId);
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

  protected updateLoanAsOfDate(event: Event): void {
    this.loanAsOfDate.set((event.target as HTMLInputElement).value);
  }

  protected updateArrearsFromDate(event: Event): void {
    this.arrearsFromDate.set((event.target as HTMLInputElement).value);
  }

  protected updateArrearsToDate(event: Event): void {
    this.arrearsToDate.set((event.target as HTMLInputElement).value);
  }

  protected exportArrearsTrend(): void {
    if (!this.canExport() || this.exportingArrearsTrend()) return;
    const generation = this.organizationGeneration;
    this.exportingArrearsTrend.set(true);
    this.api.exportLoanArrearsTrend(
      this.selectedBranchId(),
      this.auth.hasActiveOrganizationPermission('branches.manage') && !this.selectedBranchId(),
      this.arrearsFromDate(),
      this.arrearsToDate(),
    )
      .pipe(finalize(() => {
        if (generation === this.organizationGeneration) {
          this.exportingArrearsTrend.set(false);
        }
      }))
      .subscribe({
        next: (response) => {
          if (generation !== this.organizationGeneration || !response.body) return;
          const fileName = response.headers.get('content-disposition')
            ?.match(/filename="?([^";]+)"?/i)?.[1] ?? 'loan-arrears-trend.csv';
          const downloadUrl = URL.createObjectURL(response.body);
          const link = document.createElement('a');
          link.href = downloadUrl;
          link.download = fileName;
          document.body.append(link);
          link.click();
          link.remove();
          setTimeout(() => URL.revokeObjectURL(downloadUrl), 1000);
        },
      });
  }

  protected exportLoanPortfolio(): void {
    if (!this.canExport() || this.exportingLoanPortfolio()) return;
    const generation = this.organizationGeneration;
    this.exportingLoanPortfolio.set(true);
    this.api.exportLoanPortfolio(
      this.selectedBranchId(),
      this.auth.hasActiveOrganizationPermission('branches.manage') && !this.selectedBranchId(),
      this.loanAsOfDate(),
    )
      .pipe(finalize(() => {
        if (generation === this.organizationGeneration) {
          this.exportingLoanPortfolio.set(false);
        }
      }))
      .subscribe({
        next: (response) => {
          if (generation !== this.organizationGeneration || !response.body) return;
          const fileName = response.headers.get('content-disposition')
            ?.match(/filename="?([^";]+)"?/i)?.[1] ?? 'loan-portfolio.csv';
          const downloadUrl = URL.createObjectURL(response.body);
          const link = document.createElement('a');
          link.href = downloadUrl;
          link.download = fileName;
          document.body.append(link);
          link.click();
          link.remove();
          setTimeout(() => URL.revokeObjectURL(downloadUrl), 1000);
        },
      });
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
    this.api.exportTrialBalance(
      this.fromDate(),
      this.toDate(),
      this.selectedBranchId(),
      this.auth.hasActiveOrganizationPermission('branches.manage') && !this.selectedBranchId(),
    )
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
    return 'The report could not be loaded.';
  }
}
