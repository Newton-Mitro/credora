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
import {
  ChartAccountType,
  ChartOfAccount,
  ChartOfAccountsApiService,
} from '../accounting/chart-of-accounts-api.service';
import {
  CreateDepositProductPayload,
  DepositProduct,
  DepositProductPolicyVersion,
  DepositInterestCalculationMethod,
  DepositInterestCreditFrequency,
  DepositMaturityInstruction,
  DepositProductPayload,
  DepositProductType,
  DepositProductsApiService,
} from './deposit-products-api.service';

@Component({
  selector: 'app-deposit-products-page',
  imports: [FormsModule, AppIconComponent, RouterLink, PaginationComponent],
  templateUrl: './deposit-products-page.component.html',
})
export class DepositProductsPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(DepositProductsApiService);
  private readonly accountsApi = inject(ChartOfAccountsApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private organizationGeneration = 0;
  private productsRequestGeneration = 0;
  protected readonly DepositProductType = DepositProductType;
  protected readonly productTypes = [
    { value: DepositProductType.Savings, label: 'Savings' },
    { value: DepositProductType.SpecialDeposit, label: 'Special deposit' },
    { value: DepositProductType.FixedDeposit, label: 'Fixed deposit' },
    { value: DepositProductType.RecurringDeposit, label: 'Recurring deposit' },
    { value: DepositProductType.MonthlySavings, label: 'Monthly savings' },
    { value: DepositProductType.DoubleDeposit, label: 'Double deposit' },
  ];
  protected readonly interestCalculationMethods = [
    { value: DepositInterestCalculationMethod.Simple, label: 'Simple' },
    { value: DepositInterestCalculationMethod.Compound, label: 'Compound' },
  ];
  protected readonly interestCreditFrequencies = [
    { value: DepositInterestCreditFrequency.Monthly, label: 'Monthly' },
    { value: DepositInterestCreditFrequency.Quarterly, label: 'Quarterly' },
    { value: DepositInterestCreditFrequency.Annually, label: 'Annually' },
    { value: DepositInterestCreditFrequency.AtMaturity, label: 'At maturity' },
  ];
  protected readonly maturityInstructions = [
    { value: DepositMaturityInstruction.Payout, label: 'Pay out principal and interest' },
    { value: DepositMaturityInstruction.RenewPrincipal, label: 'Renew principal only' },
    { value: DepositMaturityInstruction.RenewPrincipalAndInterest, label: 'Renew principal and interest' },
  ];
  protected readonly booleanOptions = [
    { value: true, label: 'Allowed' },
    { value: false, label: 'Not allowed' },
  ];
  protected readonly hasActiveOrganization = computed(() => !!this.auth.activeOrganizationId());
  protected readonly canRead = computed(() =>
    this.auth.hasActiveOrganizationPermission('deposit-products.read') ||
      this.auth.hasActiveOrganizationPermission('deposit-products.manage'),
  );
  protected readonly canManage = computed(() =>
    this.auth.hasActiveOrganizationPermission('deposit-products.manage'),
  );
  protected readonly products = signal<DepositProduct[]>([]);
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
  protected readonly liabilityAccounts = signal<ChartOfAccount[]>([]);
  protected readonly liabilityAccountOptions = computed(() => [
    { value: '', label: 'Not configured' },
    ...this.liabilityAccounts().map((account) => ({
      value: account.id,
      label: `${account.code} — ${account.name}`,
    })),
  ]);
  protected readonly canConfigureLedger = computed(() =>
    this.canManage() &&
      (this.auth.hasActiveOrganizationPermission('accounting.chart-of-accounts.read') ||
        this.auth.hasActiveOrganizationPermission('accounting.chart-of-accounts.manage')),
  );
  protected draft: CreateDepositProductPayload = this.emptyDraft();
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
      this.editingProductId.set(null);
      this.draft = this.emptyDraft();
      this.isLoading.set(false);
      this.isSaving.set(false);
      this.processingProductId.set(null);

      if (organizationId && canRead) this.loadProducts(generation, editId, 1);
      if (organizationId && this.canConfigureLedger()) this.loadLiabilityAccounts(generation);
    });
  }

  protected changePage(page: number): void {
    if (page === this.page()) return;
    this.page.set(page);
    this.loadProducts(this.organizationGeneration, null, page);
  }

  protected editProduct(product: DepositProduct): void {
    if (!this.canManage() || this.isSaving()) return;
    void this.router.navigateByUrl(`/deposit-products/${product.id}/edit`);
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

    const payload: DepositProductPayload = {
      name: this.draft.name.trim(),
      type: this.draft.type,
      annualInterestRatePercent: this.draft.annualInterestRatePercent,
      interestCalculationMethod: this.draft.interestCalculationMethod,
      interestCreditFrequency: this.draft.interestCreditFrequency,
      minimumBalance: this.draft.minimumBalance,
      maximumBalance: this.draft.maximumBalance,
      minimumTermMonths: this.draft.minimumTermMonths,
      maximumTermMonths: this.draft.maximumTermMonths,
      maturityInstruction: this.draft.maturityInstruction,
      allowEarlyWithdrawal: this.draft.allowEarlyWithdrawal,
      earlyWithdrawalPenaltyPercent: this.draft.earlyWithdrawalPenaltyPercent,
      policyEffectiveFrom: policyEffectiveFrom?.toISOString() ?? null,
      depositLiabilityAccountId: this.draft.depositLiabilityAccountId || null,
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
        void this.router.navigateByUrl('/deposit-products/index');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected toggleActive(product: DepositProduct): void {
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
        this.successMessage.set(updated.isActive ? 'Deposit product activated.' : 'Deposit product deactivated.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected typeLabel(type: DepositProductType): string {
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
            annualInterestRatePercent: product.annualInterestRatePercent,
            interestCalculationMethod: product.interestCalculationMethod,
            interestCreditFrequency: product.interestCreditFrequency,
            minimumBalance: product.minimumBalance,
            maximumBalance: product.maximumBalance,
            minimumTermMonths: product.minimumTermMonths,
            maximumTermMonths: product.maximumTermMonths,
            maturityInstruction: product.maturityInstruction,
            allowEarlyWithdrawal: product.allowEarlyWithdrawal,
            earlyWithdrawalPenaltyPercent: product.earlyWithdrawalPenaltyPercent,
            depositLiabilityAccountId: product.depositLiabilityAccountId ?? '',
            policyEffectiveFrom: '',
          };
        },
        error: (error: unknown) => {
          if (generation === this.organizationGeneration &&
              requestGeneration === this.productsRequestGeneration) {
            this.pageError.set(error instanceof HttpErrorResponse && error.status === 404
              ? 'The deposit product could not be found in this organization.'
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

  private emptyDraft(): CreateDepositProductPayload {
    return {
      code: '',
      name: '',
      type: DepositProductType.Savings,
      annualInterestRatePercent: null,
      interestCalculationMethod: null,
      interestCreditFrequency: null,
      minimumBalance: null,
      maximumBalance: null,
      minimumTermMonths: null,
      maximumTermMonths: null,
      maturityInstruction: null,
      allowEarlyWithdrawal: null,
      earlyWithdrawalPenaltyPercent: null,
      depositLiabilityAccountId: '',
      policyEffectiveFrom: '',
    };
  }

  private loadLiabilityAccounts(generation: number): void {
    this.accountsApi.list().subscribe({
      next: (accounts) => {
        if (generation !== this.organizationGeneration) return;
        this.liabilityAccounts.set(accounts.filter((account) =>
          account.accountType === ChartAccountType.Liability &&
          account.allowDirectPosting &&
          account.isActive));
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  private toPolicyHistoryEntry(version: DepositProductPolicyVersion): PolicyHistoryEntry {
    const format = (value: number | null, suffix = '') =>
      value === null ? 'not configured' : `${value}${suffix}`;
    const calculationMethod = version.interestCalculationMethod === null
      ? 'not configured'
      : this.interestCalculationMethods.find((item) => item.value === version.interestCalculationMethod)?.label ?? 'unknown';
    const creditFrequency = version.interestCreditFrequency === null
      ? 'not configured'
      : this.interestCreditFrequencies.find((item) => item.value === version.interestCreditFrequency)?.label ?? 'unknown';
    const maturity = version.maturityInstruction === null
      ? 'not configured'
      : this.maturityInstructions.find((item) => item.value === version.maturityInstruction)?.label ?? 'unknown';
    const earlyWithdrawal = version.allowEarlyWithdrawal === null
      ? 'not configured'
      : version.allowEarlyWithdrawal ? 'allowed' : 'not allowed';

    return {
      id: version.id,
      effectiveFrom: version.effectiveFrom,
      effectiveTo: version.effectiveTo,
      createdAt: version.createdAt,
      createdById: version.createdById,
      summary: [
        this.typeLabel(version.type),
        `Rate ${format(version.annualInterestRatePercent, '%')} (${calculationMethod})`,
        `Credit ${creditFrequency}`,
        `Balance ${format(version.minimumBalance)}-${format(version.maximumBalance)}`,
        `Term ${format(version.minimumTermMonths)}-${format(version.maximumTermMonths)} months`,
        `Maturity ${maturity}`,
        `Early withdrawal ${earlyWithdrawal} (penalty ${format(version.earlyWithdrawalPenaltyPercent, '%')})`,
      ].join(' · '),
    };
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 0) return 'The server could not be reached. Check the connection and try again.';
      if (error.status === 403) return 'You do not have permission to perform this deposit product action.';
      if (error.status === 409) return 'A product with this code already exists in this organization.';
      if (error.status >= 500) return 'The server could not complete the request. Try again later.';
      if (typeof error.error === 'string' && error.error.trim()) return error.error;
    }
    return 'The request could not be completed. Try again.';
  }
}
