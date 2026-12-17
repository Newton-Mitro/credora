import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize, forkJoin, map } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { AppIconComponent } from '../shared/app-icon.component';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { PaginationComponent } from '../shared/pagination.component';
import { PolicyHistoryEntry } from '../shared/policy-history.component';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import {
  ChartAccountType,
  ChartOfAccount,
  ChartOfAccountsApiService,
} from '../accounting/chart-of-accounts-api.service';
import {
  CreateLoanProductPayload,
  LoanProduct,
  LoanProductPolicyVersion,
  LoanProductPayload,
  LoanProductType,
  LoanInterestCalculationMethod,
  LoanRepaymentFrequency,
  LoanProductsApiService,
} from './loan-products-api.service';

@Component({
  selector: 'app-loan-products-page',
  imports: [FormsModule, AppIconComponent, RouterLink, PaginationComponent],
  templateUrl: './loan-products-page.component.html',
})
export class LoanProductsPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(LoanProductsApiService);
  private readonly accountsApi = inject(ChartOfAccountsApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private organizationGeneration = 0;
  private productsRequestGeneration = 0;
  protected readonly LoanProductType = LoanProductType;
  protected readonly productTypes = [
    { value: LoanProductType.GeneralLoan, label: 'General loan' },
    { value: LoanProductType.PersonalLoan, label: 'Personal loan' },
    { value: LoanProductType.SmeLoan, label: 'SME loan' },
    { value: LoanProductType.EducationLoan, label: 'Education loan' },
    { value: LoanProductType.EmergencyLoan, label: 'Emergency loan' },
    { value: LoanProductType.BusinessLoan, label: 'Business loan' },
  ];
  protected readonly interestCalculationMethods = [
    { value: LoanInterestCalculationMethod.Flat, label: 'Flat rate' },
    { value: LoanInterestCalculationMethod.ReducingBalance, label: 'Reducing balance' },
  ];
  protected readonly repaymentFrequencies = [
    { value: LoanRepaymentFrequency.Weekly, label: 'Weekly' },
    { value: LoanRepaymentFrequency.Fortnightly, label: 'Fortnightly' },
    { value: LoanRepaymentFrequency.Monthly, label: 'Monthly' },
  ];
  protected readonly booleanOptions = [
    { value: true, label: 'Required' },
    { value: false, label: 'Not required' },
  ];
  protected readonly hasActiveOrganization = computed(() => !!this.auth.activeOrganizationId());
  protected readonly canRead = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-products.read') ||
      this.auth.hasActiveOrganizationPermission('loan-products.manage'),
  );
  protected readonly canManage = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-products.manage'),
  );
  protected readonly products = signal<LoanProduct[]>([]);
  protected readonly page = signal(1);
  protected readonly pageSize = DEFAULT_PAGE_SIZE;
  protected readonly totalCount = signal(0);
  protected readonly isLoading = signal(false);
  protected readonly isSaving = signal(false);
  protected readonly processingProductId = signal<string | null>(null);
  protected readonly editingProductId = signal<string | null>(null);
  protected readonly pageError = signal<string | null>(null);
  protected readonly actionError = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);
  protected readonly policyHistoryEntries = signal<PolicyHistoryEntry[]>([]);
  protected readonly receivableAccounts = signal<ChartOfAccount[]>([]);
  protected readonly incomeAccounts = signal<ChartOfAccount[]>([]);
  protected readonly expenseAccounts = signal<ChartOfAccount[]>([]);
  protected readonly receivableAccountOptions = computed(() => [
    { value: '', label: 'Not configured' },
    ...this.receivableAccounts().map((account) => ({
      value: account.id,
      label: `${account.code} — ${account.name}`,
    })),
  ]);
  protected readonly incomeAccountOptions = computed(() => [
    { value: '', label: 'Not configured' },
    ...this.incomeAccounts().map((account) => ({
      value: account.id,
      label: `${account.code} — ${account.name}`,
    })),
  ]);
  protected readonly expenseAccountOptions = computed(() => [
    { value: '', label: 'Not configured' },
    ...this.expenseAccounts().map((account) => ({
      value: account.id,
      label: `${account.code} — ${account.name}`,
    })),
  ]);
  protected readonly canConfigureLedger = computed(() =>
    this.canManage() &&
      (this.auth.hasActiveOrganizationPermission('accounting.chart-of-accounts.read') ||
        this.auth.hasActiveOrganizationPermission('accounting.chart-of-accounts.manage')),
  );
  protected draft: CreateLoanProductPayload = this.emptyDraft();
  protected readonly editId = toSignal(
    this.route.paramMap.pipe(map((params) => params.get('id'))),
    { initialValue: this.route.snapshot.paramMap.get('id') },
  );

  constructor() {
    effect(() => {
      const organizationId = this.auth.activeOrganizationId();
      const canRead = this.canRead();
      const editId = this.editId();
      const generation = ++this.organizationGeneration;

      this.products.set([]);
      this.page.set(1);
      this.totalCount.set(0);
      this.pageError.set(null);
      this.actionError.set(null);
      this.successMessage.set(null);
      this.policyHistoryEntries.set([]);
      this.receivableAccounts.set([]);
      this.incomeAccounts.set([]);
      this.editingProductId.set(null);
      this.draft = this.emptyDraft();
      this.isLoading.set(false);
      this.isSaving.set(false);
      this.processingProductId.set(null);
      this.receivableAccounts.set([]);

      if (organizationId && canRead) this.loadProducts(generation, editId, 1);
      if (organizationId && this.canConfigureLedger()) this.loadReceivableAccounts(generation);
    });
  }

  protected changePage(page: number): void {
    if (page === this.page()) return;
    this.page.set(page);
    this.loadProducts(this.organizationGeneration, null, page);
  }

  protected editProduct(product: LoanProduct): void {
    if (!this.canManage() || this.isSaving()) return;
    void this.router.navigateByUrl(`/loan-products/${product.id}/edit`);
  }

  protected cancelForm(): void {
    this.editingProductId.set(null);
    this.draft = this.emptyDraft();
    this.clearMessages();
  }

  protected saveProduct(form: NgForm): void {
    if (form.invalid || !this.canManage() || this.isSaving()) {
      form.control.markAllAsTouched();
      return;
    }

    const generation = this.organizationGeneration;
    const editingId = this.editingProductId();
    const policyEffectiveFrom = this.draft.policyEffectiveFrom
      ? new Date(this.draft.policyEffectiveFrom)
      : null;
    if (policyEffectiveFrom &&
        (!Number.isFinite(policyEffectiveFrom.getTime()) || policyEffectiveFrom.getTime() < Date.now())) {
      this.actionError.set('Choose a policy effective time that is now or in the future.');
      return;
    }

    const payload: LoanProductPayload = {
      name: this.draft.name.trim(),
      type: this.draft.type,
      loanReceivableAccountId: this.draft.loanReceivableAccountId || null,
      interestIncomeAccountId: this.draft.interestIncomeAccountId || null,
      processingFeeIncomeAccountId: this.draft.processingFeeIncomeAccountId || null,
      lateFeeIncomeAccountId: this.draft.lateFeeIncomeAccountId || null,
      writeOffExpenseAccountId: this.draft.writeOffExpenseAccountId || null,
      annualRatePercent: this.draft.annualRatePercent,
      interestCalculationMethod: this.draft.interestCalculationMethod,
      minimumTermMonths: this.draft.minimumTermMonths,
      maximumTermMonths: this.draft.maximumTermMonths,
      repaymentFrequency: this.draft.repaymentFrequency,
      gracePeriodDays: this.draft.gracePeriodDays,
      processingFeePercent: this.draft.processingFeePercent,
      lateFeePercent: this.draft.lateFeePercent,
      requiresGuarantor: this.draft.requiresGuarantor,
      requiresCollateral: this.draft.requiresCollateral,
      policyEffectiveFrom: policyEffectiveFrom?.toISOString() ?? null,
    };
    if (payload.name.length < 2 || payload.name.length > 120 || !this.productTypes.some((item) => item.value === payload.type)) {
      this.actionError.set('Enter a product name and select a valid product type.');
      return;
    }

    const code = this.draft.code.trim();
    if (!editingId && (code.length < 2 || code.length > 30)) {
      this.actionError.set('Product code must be between 2 and 30 characters.');
      return;
    }

    this.clearMessages();
    this.isSaving.set(true);
    const request = editingId
      ? this.api.update(editingId, payload)
      : this.api.create({ ...payload, code });

    request.pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.isSaving.set(false);
      }),
    ).subscribe({
      next: (product) => {
        if (generation !== this.organizationGeneration) return;
        this.products.update((products) => {
          const index = products.findIndex((item) => item.id === product.id);
          if (index < 0) return [...products, product].sort((a, b) => a.name.localeCompare(b.name));
          return products.map((item) => item.id === product.id ? product : item)
            .sort((a, b) => a.name.localeCompare(b.name));
        });
        void this.router.navigateByUrl('/loan-products/index');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected toggleActive(product: LoanProduct): void {
    if (!this.canManage() || this.processingProductId()) return;
    const generation = this.organizationGeneration;
    this.actionError.set(null);
    this.successMessage.set(null);
    this.processingProductId.set(product.id);
    this.api.setActive(product.id, !product.isActive).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.processingProductId.set(null);
      }),
    ).subscribe({
      next: (updated) => {
        if (generation !== this.organizationGeneration) return;
        this.products.update((products) => products.map((item) => item.id === updated.id ? updated : item));
        this.successMessage.set(updated.isActive ? 'Loan product activated.' : 'Loan product deactivated.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected typeLabel(type: LoanProductType): string {
    return this.productTypes.find((item) => item.value === type)?.label ?? 'Unknown';
  }

  private loadProducts(generation: number, editId: string | null, page: number): void {
    const requestGeneration = ++this.productsRequestGeneration;
    this.isLoading.set(true);
    if (editId) {
      forkJoin({
        product: this.api.getById(editId),
        policyHistory: this.api.getPolicyHistory(editId),
      }).pipe(
        finalize(() => {
          if (generation === this.organizationGeneration &&
              requestGeneration === this.productsRequestGeneration) this.isLoading.set(false);
        }),
      ).subscribe({
        next: ({ product, policyHistory }) => {
          if (generation !== this.organizationGeneration ||
              requestGeneration !== this.productsRequestGeneration) return;
          this.products.set([product]);
          this.policyHistoryEntries.set(policyHistory.map((version) => this.toPolicyHistoryEntry(version)));
          this.totalCount.set(1);
          this.editingProductId.set(product.id);
          this.draft = {
            code: product.code,
            name: product.name,
            type: product.type,
            loanReceivableAccountId: product.loanReceivableAccountId ?? '',
            interestIncomeAccountId: product.interestIncomeAccountId ?? '',
            processingFeeIncomeAccountId: product.processingFeeIncomeAccountId ?? '',
            lateFeeIncomeAccountId: product.lateFeeIncomeAccountId ?? '',
            writeOffExpenseAccountId: product.writeOffExpenseAccountId ?? '',
            annualRatePercent: product.annualRatePercent,
            interestCalculationMethod: product.interestCalculationMethod,
            minimumTermMonths: product.minimumTermMonths,
            maximumTermMonths: product.maximumTermMonths,
            repaymentFrequency: product.repaymentFrequency,
            gracePeriodDays: product.gracePeriodDays,
            processingFeePercent: product.processingFeePercent,
            lateFeePercent: product.lateFeePercent,
            requiresGuarantor: product.requiresGuarantor,
            requiresCollateral: product.requiresCollateral,
            policyEffectiveFrom: '',
          };
        },
        error: (error: unknown) => {
          if (generation === this.organizationGeneration &&
              requestGeneration === this.productsRequestGeneration) {
            this.pageError.set(error instanceof HttpErrorResponse && error.status === 404
              ? 'The loan product could not be found in this organization.'
              : this.describeError(error));
          }
        },
      });
      return;
    }

    if (this.route.snapshot.routeConfig?.path !== 'index') {
      this.isLoading.set(false);
      return;
    }

    this.api.listPage(page, this.pageSize).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration &&
            requestGeneration === this.productsRequestGeneration) this.isLoading.set(false);
      }),
    ).subscribe({
      next: (result) => {
        if (generation === this.organizationGeneration &&
            requestGeneration === this.productsRequestGeneration) {
          this.products.set(result.items);
          this.totalCount.set(result.totalCount);
        }
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration &&
            requestGeneration === this.productsRequestGeneration) {
          this.pageError.set(this.describeError(error));
        }
      },
    });
  }

  private clearMessages(): void {
    this.actionError.set(null);
    this.successMessage.set(null);
  }

  private emptyDraft(): CreateLoanProductPayload {
    return {
      code: '',
      name: '',
      type: LoanProductType.GeneralLoan,
      loanReceivableAccountId: '',
      interestIncomeAccountId: '',
      processingFeeIncomeAccountId: '',
      lateFeeIncomeAccountId: '',
      writeOffExpenseAccountId: '',
      annualRatePercent: null,
      interestCalculationMethod: null,
      minimumTermMonths: null,
      maximumTermMonths: null,
      repaymentFrequency: null,
      gracePeriodDays: null,
      processingFeePercent: null,
      lateFeePercent: null,
      requiresGuarantor: null,
      requiresCollateral: null,
      policyEffectiveFrom: '',
    };
  }

  private loadReceivableAccounts(generation: number): void {
    this.accountsApi.list().subscribe({
      next: (accounts) => {
        if (generation !== this.organizationGeneration) return;
        this.receivableAccounts.set(accounts.filter((account) =>
          account.accountType === ChartAccountType.Asset &&
          account.allowDirectPosting &&
          account.isActive));
        this.incomeAccounts.set(accounts.filter((account) =>
          account.accountType === ChartAccountType.Income &&
          account.allowDirectPosting &&
          account.isActive));
        this.expenseAccounts.set(accounts.filter((account) =>
          account.accountType === ChartAccountType.Expense &&
          account.allowDirectPosting &&
          account.isActive));
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  private toPolicyHistoryEntry(version: LoanProductPolicyVersion): PolicyHistoryEntry {
    const format = (value: number | null, suffix = '') =>
      value === null ? 'not configured' : `${value}${suffix}`;
    const interestMethod = version.interestCalculationMethod === null
      ? 'not configured'
      : this.interestCalculationMethods.find((item) => item.value === version.interestCalculationMethod)?.label ?? 'unknown';
    const frequency = version.repaymentFrequency === null
      ? 'not configured'
      : this.repaymentFrequencies.find((item) => item.value === version.repaymentFrequency)?.label ?? 'unknown';
    const policy = (value: boolean | null) =>
      value === null ? 'not configured' : value ? 'required' : 'not required';

    return {
      id: version.id,
      effectiveFrom: version.effectiveFrom,
      effectiveTo: version.effectiveTo,
      createdAt: version.createdAt,
      createdById: version.createdById,
      summary: [
        `Rate ${format(version.annualRatePercent, '%')} (${interestMethod})`,
        `Term ${format(version.minimumTermMonths)}–${format(version.maximumTermMonths)} months`,
        `Repayment ${frequency}`,
        `Grace ${format(version.gracePeriodDays)} days`,
        `Fees ${format(version.processingFeePercent, '%')} processing / ${format(version.lateFeePercent, '%')} late`,
        `Guarantor ${policy(version.requiresGuarantor)}`,
        `Collateral ${policy(version.requiresCollateral)}`,
      ].join(' · '),
    };
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 0) return 'The server could not be reached. Check the connection and try again.';
      if (error.status === 403) return 'You do not have permission to perform this loan product action.';
      if (error.status === 409) return 'A product with this code already exists in this organization.';
      if (error.status >= 500) return 'The server could not complete the request. Try again later.';
      if (typeof error.error === 'string' && error.error.trim()) return error.error;
    }
    return 'The request could not be completed. Try again.';
  }
}
