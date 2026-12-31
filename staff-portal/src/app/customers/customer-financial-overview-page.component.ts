import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, effect, inject, signal, WritableSignal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { EMPTY, expand, finalize, Observable, reduce } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { DepositAccount, DepositAccountStatus, DepositAccountsApiService } from '../deposits/deposit-accounts-api.service';
import { LoanAccountStatus, LoanApplication, LoanApplicationRepaymentInstallment, LoanApplicationsApiService } from '../loans/loan-applications-api.service';
import { ShareAccount, ShareAccountsApiService } from '../shares/share-accounts-api.service';
import { IdentifierDisplayComponent } from '../shared/identifier-display.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { PagedResult } from '../shared/pagination';
import { CustomerStatus, CustomerSummary, CustomerType, CustomersApiService } from './customers-api.service';

const CUSTOMER_PAGE_SIZE = 10;
const DATA_PAGE_SIZE = 100;

interface LoanDueSummary {
  application: LoanApplication;
  currentDue: number;
  previousDue: number;
  firstDueInstallmentId: string;
}

@Component({
  selector: 'app-customer-financial-overview-page',
  imports: [DecimalPipe, FormsModule, IdentifierDisplayComponent, RouterLink, TextFieldComponent],
  templateUrl: './customer-financial-overview-page.component.html',
})
export class CustomerFinancialOverviewPageComponent {
  private readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly customersApi = inject(CustomersApiService);
  private readonly depositsApi = inject(DepositAccountsApiService);
  private readonly shareAccountsApi = inject(ShareAccountsApiService);
  private readonly loansApi = inject(LoanApplicationsApiService);
  private requestGeneration = 0;

  protected readonly hasActiveOrganization = computed(() => !!this.auth.activeOrganizationId());
  protected readonly canReadCustomers = computed(() =>
    this.auth.hasActiveOrganizationPermission('customers.read'),
  );
  protected readonly canReadDeposits = computed(() =>
    this.auth.hasActiveOrganizationPermission('deposit-accounts.read'),
  );
  protected readonly canReadShares = computed(() =>
    this.auth.hasActiveOrganizationPermission('share-accounts.read') &&
    this.auth.hasActiveOrganizationPermission('members.read') &&
    this.auth.hasActiveOrganizationPermission('customers.read'),
  );
  protected readonly canReadLoans = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-applications.read'),
  );
  protected readonly canRecordRepayment = computed(() =>
    this.canReadLoans() &&
    this.auth.hasActiveOrganizationPermission('loan-applications.record-repayment'),
  );

  protected readonly searchTerm = signal('');
  protected readonly searchResults = signal<CustomerSummary[]>([]);
  protected readonly isSearching = signal(false);
  protected readonly searchError = signal('');
  protected readonly selectedCustomer = signal<CustomerSummary | null>(null);

  protected readonly deposits = signal<DepositAccount[]>([]);
  protected readonly shareAccounts = signal<ShareAccount[]>([]);
  protected readonly loanApplications = signal<LoanApplication[]>([]);
  protected readonly isLoadingDeposits = signal(false);
  protected readonly isLoadingShares = signal(false);
  protected readonly isLoadingLoans = signal(false);
  protected readonly depositError = signal('');
  protected readonly shareError = signal('');
  protected readonly loanError = signal('');

  protected readonly activeDepositTotals = computed(() => {
    const totals = new Map<string, number>();
    for (const account of this.deposits()) {
      if (account.status === DepositAccountStatus.Active) {
        totals.set(account.currencyCode, (totals.get(account.currencyCode) ?? 0) + account.currentBalance);
      }
    }
    return [...totals].map(([currencyCode, balance]) => ({ currencyCode, balance }));
  });

  protected readonly loanDueSummaries = computed<LoanDueSummary[]>(() =>
    this.loanApplications()
      .filter((application) =>
        application.loanAccount?.status === LoanAccountStatus.Active &&
        application.repaymentSchedule !== null,
      )
      .map((application) => {
        let currentDue = 0;
        let previousDue = 0;
        let firstDueInstallmentId = '';
        for (const installment of application.repaymentSchedule?.installments ?? []) {
          const outstanding = this.installmentOutstanding(installment);
          if (outstanding <= 0) continue;
          if (!firstDueInstallmentId && installment.dueDate <= this.today()) {
            firstDueInstallmentId = installment.id;
          }
          if (this.isPreviousDue(installment, application.repaymentSchedule?.gracePeriodDays ?? 0)) {
            previousDue += outstanding;
          } else if (installment.dueDate <= this.today()) {
            currentDue += outstanding;
          }
        }
        return { application, currentDue, previousDue, firstDueInstallmentId };
      })
      .filter((summary) => summary.currentDue > 0 || summary.previousDue > 0),
  );

  protected readonly depositAccountStatus = DepositAccountStatus;
  protected readonly CustomerStatus = CustomerStatus;
  protected readonly CustomerType = CustomerType;

  constructor() {
    effect(() => {
      this.auth.activeOrganizationId();
      this.requestGeneration += 1;
      this.searchResults.set([]);
      this.searchError.set('');
      this.isSearching.set(false);
      this.selectedCustomer.set(null);
      this.clearFinancialData();
    });
  }

  protected customerName(customer: CustomerSummary): string {
    return customer.customerType === CustomerType.Organization
      ? customer.organizationName || 'Unnamed organization'
      : [customer.firstName, customer.lastName].filter(Boolean).join(' ') || 'Unnamed customer';
  }

  protected searchCustomers(): void {
    const generation = ++this.requestGeneration;
    const search = this.searchTerm().trim();
    this.searchError.set('');
    this.searchResults.set([]);
    this.isSearching.set(false);
    this.selectedCustomer.set(null);
    this.clearFinancialData();

    if (!search) {
      this.searchError.set('Enter a customer name, phone number, or email to search.');
      return;
    }
    if (!this.hasActiveOrganization() || !this.canReadCustomers()) return;

    this.isSearching.set(true);
    this.customersApi.listPage(1, CUSTOMER_PAGE_SIZE, search)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          if (generation === this.requestGeneration) this.isSearching.set(false);
        }),
      )
      .subscribe({
        next: (result) => {
          if (generation !== this.requestGeneration) return;
          this.searchResults.set(result.items);
          if (result.items.length === 0) this.searchError.set('No customers match your search.');
        },
        error: (error: unknown) => {
          if (generation === this.requestGeneration) this.searchError.set(this.errorMessage(error));
        },
      });
  }

  protected selectCustomer(customer: CustomerSummary): void {
    this.selectedCustomer.set(customer);
    this.searchResults.set([]);
    this.clearFinancialData();
    const generation = ++this.requestGeneration;

    this.loadSection(
      this.canReadDeposits(),
      (page, customerId) => this.depositsApi.listPage(page, DATA_PAGE_SIZE, '', customerId),
      customer.id,
      this.deposits,
      this.isLoadingDeposits,
      this.depositError,
      generation,
    );
    this.loadSection(
      this.canReadShares(),
      (page, customerId) => this.shareAccountsApi.listAccountsPage(page, DATA_PAGE_SIZE, '', customerId),
      customer.id,
      this.shareAccounts,
      this.isLoadingShares,
      this.shareError,
      generation,
    );
    this.loadSection(
      this.canReadLoans(),
      (page, customerId) => this.loansApi.listPage(page, DATA_PAGE_SIZE, customerId),
      customer.id,
      this.loanApplications,
      this.isLoadingLoans,
      this.loanError,
      generation,
    );
  }

  protected clearSelection(): void {
    this.requestGeneration += 1;
    this.selectedCustomer.set(null);
    this.clearFinancialData();
  }

  protected depositStatusLabel(status: DepositAccountStatus): string {
    switch (status) {
      case DepositAccountStatus.Active: return 'Active';
      case DepositAccountStatus.PendingApproval: return 'Pending approval';
      case DepositAccountStatus.Declined: return 'Declined';
      default: return 'Unknown';
    }
  }

  protected loanStatusLabel(status: number): string {
    return [
      'Draft', 'Submitted', 'Eligible', 'Ineligible', 'More information required',
      'Approved', 'Declined', 'Sanctioned', 'Disbursement recorded',
      'Repayment schedule recorded', 'Repayment recorded',
    ][status] ?? 'Unknown';
  }

  protected loanOutstanding(application: LoanApplication): number {
    return application.loanAccount?.totalOutstanding ?? 0;
  }

  protected installmentOutstanding(installment: LoanApplicationRepaymentInstallment): number {
    return Math.max(
      0,
      installment.principalAmount + installment.interestAmount -
        installment.repaymentEntries
          .filter((entry) => !entry.isReversed && entry.receiptConfirmation !== null)
          .reduce((total, entry) => total + entry.amount, 0),
    );
  }

  private loadSection<T>(
    allowed: boolean,
    loadPage: (page: number, customerId: string) => Observable<PagedResult<T>>,
    customerId: string,
    data: WritableSignal<T[]>,
    loading: WritableSignal<boolean>,
    error: WritableSignal<string>,
    generation: number,
  ): void {
    if (!allowed) return;
    loading.set(true);
    this.loadAllPages((page) => loadPage(page, customerId))
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => {
          if (generation === this.requestGeneration) loading.set(false);
        }),
      )
      .subscribe({
        next: (items) => {
          if (generation === this.requestGeneration) data.set(items);
        },
        error: (cause: unknown) => {
          if (generation === this.requestGeneration) error.set(this.errorMessage(cause));
        },
      });
  }

  private loadAllPages<T>(loadPage: (page: number) => Observable<PagedResult<T>>): Observable<T[]> {
    return loadPage(1).pipe(
      expand((result) =>
        result.page < Math.ceil(result.totalCount / DATA_PAGE_SIZE)
          ? loadPage(result.page + 1)
          : EMPTY,
      ),
      reduce((items, result) => [...items, ...result.items], [] as T[]),
    );
  }

  private isPreviousDue(installment: LoanApplicationRepaymentInstallment, gracePeriodDays: number): boolean {
    const overdueDate = new Date(`${installment.dueDate}T00:00:00Z`);
    overdueDate.setUTCDate(overdueDate.getUTCDate() + gracePeriodDays + 1);
    return this.today() >= overdueDate.toISOString().slice(0, 10);
  }

  private today(): string {
    const today = new Date();
    return `${today.getFullYear()}-${String(today.getMonth() + 1).padStart(2, '0')}-${String(today.getDate()).padStart(2, '0')}`;
  }

  private clearFinancialData(): void {
    this.deposits.set([]);
    this.shareAccounts.set([]);
    this.loanApplications.set([]);
    this.isLoadingDeposits.set(false);
    this.isLoadingShares.set(false);
    this.isLoadingLoans.set(false);
    this.depositError.set('');
    this.shareError.set('');
    this.loanError.set('');
  }

  private errorMessage(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (typeof error.error === 'string' && error.error.trim()) return error.error;
      if (typeof error.error?.detail === 'string' && error.error.detail.trim()) return error.error.detail;
    }
    return 'The request could not be completed. Please try again.';
  }
}
