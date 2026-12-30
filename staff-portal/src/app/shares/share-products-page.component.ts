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
  CreateShareProductPayload,
  ShareDividendMethod,
  ShareProduct,
  ShareProductPolicyVersion,
  ShareProductsApiService,
} from './share-products-api.service';

@Component({
  selector: 'app-share-products-page',
  imports: [FormsModule, AppIconComponent, RouterLink, PaginationComponent],
  templateUrl: './share-products-page.component.html',
})
export class ShareProductsPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(ShareProductsApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private organizationGeneration = 0;
  private productsRequestGeneration = 0;
  protected readonly dividendMethods = [
    { value: ShareDividendMethod.DeclaredRate, label: 'Declared rate' },
    { value: ShareDividendMethod.PatronageBased, label: 'Patronage-based' },
  ];
  protected readonly booleanOptions = [
    { value: true, label: 'Allowed' },
    { value: false, label: 'Not allowed' },
  ];
  protected readonly hasActiveOrganization = computed(() => !!this.auth.activeOrganizationId());
  protected readonly canRead = computed(() =>
    this.auth.hasActiveOrganizationPermission('share-products.read') ||
      this.auth.hasActiveOrganizationPermission('share-products.manage'),
  );
  protected readonly canManage = computed(() =>
    this.auth.hasActiveOrganizationPermission('share-products.manage'),
  );
  protected readonly products = signal<ShareProduct[]>([]);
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
  protected draft: CreateShareProductPayload = this.emptyDraft();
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
    });
  }

  protected changePage(page: number): void {
    if (page === this.page()) return;
    this.page.set(page);
    this.loadProducts(this.organizationGeneration, null, page);
  }

  protected editProduct(product: ShareProduct): void {
    if (!this.canManage() || this.isSaving()) return;
    void this.router.navigateByUrl(`/share-products/${product.id}/edit`);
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

    const payload = {
      name: this.draft.name.trim(),
      shareClass: this.draft.shareClass.trim(),
      unitValue: Number(this.draft.unitValue),
      minimumSubscriptionUnits: this.draft.minimumSubscriptionUnits,
      maximumSubscriptionUnits: this.draft.maximumSubscriptionUnits,
      transferAllowed: this.draft.transferAllowed,
      redemptionAllowed: this.draft.redemptionAllowed,
      minimumHoldingPeriodDays: this.draft.minimumHoldingPeriodDays,
      dividendMethod: this.draft.dividendMethod,
      dividendRatePercent: this.draft.dividendRatePercent,
      policyEffectiveFrom: policyEffectiveFrom?.toISOString() ?? null,
    };
    if (!payload.name || !payload.shareClass || !Number.isFinite(payload.unitValue) || payload.unitValue <= 0) {
      this.actionError.set('Enter a name, share class, and positive unit value.');
      return;
    }
    if ((String(payload.unitValue).split('.')[1]?.length ?? 0) > 4 ||
        payload.unitValue > 99_999_999_999_999.9999) {
      this.actionError.set('Unit value can have at most four decimal places.');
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
        void this.router.navigateByUrl('/share-products/index');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected toggleActive(product: ShareProduct): void {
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
        this.successMessage.set(updated.isActive ? 'Share product activated.' : 'Share product deactivated.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected formatValue(product: ShareProduct): string {
    return `${product.currencyCode} ${product.unitValue.toFixed(4)}`;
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
            shareClass: product.shareClass,
            unitValue: product.unitValue,
            minimumSubscriptionUnits: product.minimumSubscriptionUnits,
            maximumSubscriptionUnits: product.maximumSubscriptionUnits,
            transferAllowed: product.transferAllowed,
            redemptionAllowed: product.redemptionAllowed,
            minimumHoldingPeriodDays: product.minimumHoldingPeriodDays,
            dividendMethod: product.dividendMethod,
            dividendRatePercent: product.dividendRatePercent,
            policyEffectiveFrom: '',
          };
        },
        error: (error: unknown) => {
          if (generation === this.organizationGeneration &&
              requestGeneration === this.productsRequestGeneration) {
            this.pageError.set(error instanceof HttpErrorResponse && error.status === 404
              ? 'The share product could not be found in this organization.'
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
          this.pageError.set(error instanceof HttpErrorResponse && error.status === 404
            ? 'The share product could not be found in this organization.'
            : this.describeError(error));
        }
      },
    });
  }

  private clearMessages(): void {
    this.actionError.set(null);
    this.successMessage.set(null);
  }

  private emptyDraft(): CreateShareProductPayload {
    return {
      code: '',
      name: '',
      shareClass: '',
      unitValue: 1,
      minimumSubscriptionUnits: null,
      maximumSubscriptionUnits: null,
      transferAllowed: null,
      redemptionAllowed: null,
      minimumHoldingPeriodDays: null,
      dividendMethod: null,
      dividendRatePercent: null,
      policyEffectiveFrom: '',
    };
  }

  private toPolicyHistoryEntry(version: ShareProductPolicyVersion): PolicyHistoryEntry {
    const format = (value: number | null, suffix = '') =>
      value === null ? 'not configured' : `${value}${suffix}`;
    const policy = (value: boolean | null) =>
      value === null ? 'not configured' : value ? 'allowed' : 'not allowed';
    const dividendMethod = version.dividendMethod === null
      ? 'not configured'
      : this.dividendMethods.find((item) => item.value === version.dividendMethod)?.label ?? 'unknown';

    return {
      id: version.id,
      effectiveFrom: version.effectiveFrom,
      effectiveTo: version.effectiveTo,
      createdAt: version.createdAt,
      createdById: version.createdById,
      summary: [
        `${version.shareClass}, unit value ${version.unitValue}`,
        `Minimum purchase ${format(version.minimumSubscriptionUnits)} units`,
        `Maximum holding ${format(version.maximumSubscriptionUnits)} units`,
        `Transfer ${policy(version.transferAllowed)}`,
        `Redemption ${policy(version.redemptionAllowed)}`,
        `Minimum holding ${format(version.minimumHoldingPeriodDays)} days`,
        `Dividend ${dividendMethod} (${format(version.dividendRatePercent, '%')})`,
      ].join(' · '),
    };
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 0) return 'The server could not be reached. Check the connection and try again.';
      if (error.status === 403) return 'You do not have permission to perform this share product action.';
      if (error.status === 409) return 'A product with this code already exists in this organization.';
      if (error.status >= 500) return 'The server could not complete the request. Try again later.';
      if (typeof error.error === 'string' && error.error.trim()) return error.error;
    }
    return 'The request could not be completed. Try again.';
  }
}
