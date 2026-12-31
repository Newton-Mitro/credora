import { DatePipe, DecimalPipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize, forkJoin } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { BranchOptionsService } from '../shared/branch-options.service';
import { CustomersApiService, CustomerStatus, CustomerSummary, CustomerType } from '../customers/customers-api.service';
import { AppIconComponent } from '../shared/app-icon.component';
import { IdentifierDisplayComponent } from '../shared/identifier-display.component';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { PaginationComponent } from '../shared/pagination.component';
import { UserFeedbackService } from '../shared/user-feedback.service';
import { DepositProduct, DepositProductsApiService } from './deposit-products-api.service';
import {
  DepositAccount,
  DepositAccountDecision,
  DepositAccountStatus,
  DepositAccountsApiService,
} from './deposit-accounts-api.service';

@Component({
  selector: 'app-deposit-accounts-page',
  imports: [DatePipe, DecimalPipe, FormsModule, AppIconComponent, IdentifierDisplayComponent, RouterLink, PaginationComponent],
  templateUrl: './deposit-accounts-page.component.html',
})
export class DepositAccountsPageComponent {
  private readonly auth = inject(AuthService);
  protected readonly branchOptions = inject(BranchOptionsService);
  private readonly api = inject(DepositAccountsApiService);
  private readonly customersApi = inject(CustomersApiService);
  private readonly productsApi = inject(DepositProductsApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly feedback = inject(UserFeedbackService);
  private organizationGeneration = 0;
  protected readonly isIndexPage = this.route.snapshot.routeConfig?.path === 'index';
  protected readonly DepositAccountStatus = DepositAccountStatus;
  protected readonly DepositAccountDecision = DepositAccountDecision;
  protected readonly page = signal(1);
  protected readonly pageSize = DEFAULT_PAGE_SIZE;
  protected readonly totalCount = signal(0);
  protected readonly hasActiveOrganization = computed(() => !!this.auth.activeOrganizationId());
  protected readonly currentUserId = computed(() => this.auth.currentUser()?.id ?? null);
  protected readonly canReadAccounts = computed(() =>
    this.auth.hasActiveOrganizationPermission('deposit-accounts.read') &&
    this.auth.hasActiveOrganizationPermission('customers.read'),
  );
  protected readonly canOpenAccounts = computed(() =>
    this.auth.hasActiveOrganizationPermission('deposit-accounts.open') &&
    this.canReadAccounts() &&
    (this.auth.hasActiveOrganizationPermission('deposit-products.read') ||
      this.auth.hasActiveOrganizationPermission('deposit-products.manage')),
  );
  protected readonly canApproveAccounts = computed(() =>
    this.auth.hasActiveOrganizationPermission('deposit-accounts.approve') &&
    this.canReadAccounts(),
  );
  protected readonly canAccessPage = computed(() => this.canReadAccounts());
  protected readonly accounts = signal<DepositAccount[]>([]);
  protected readonly customers = signal<CustomerSummary[]>([]);
  protected readonly products = signal<DepositProduct[]>([]);
  protected readonly customerOptions = computed(() =>
    this.customers()
      .filter((customer) => customer.status === CustomerStatus.Verified)
      .map((customer) => ({ value: customer.id, label: this.customerName(customer) })),
  );
  protected readonly productOptions = computed(() =>
    this.products()
      .filter((product) => product.isActive)
      .map((product) => ({ value: product.id, label: `${product.name} (${product.code})` })),
  );
  protected readonly isLoading = signal(false);
  protected readonly isLoadingOptions = signal(false);
  protected readonly isOpening = signal(false);
  protected readonly processingAccountId = signal<string | null>(null);
  protected readonly pageError = signal<string | null>(null);
  protected readonly optionsError = signal<string | null>(null);
  protected readonly actionError = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);
  protected readonly reviewNotesByAccount = signal<Record<string, string>>({});
  protected customerIdDraft = '';
  protected depositProductIdDraft = '';
  protected branchIdDraft: string | null = null;
  constructor() {
    effect(() => {
      const organizationId = this.auth.activeOrganizationId();
      const canRead = this.canReadAccounts();
      const canOpen = this.canOpenAccounts();
      const generation = ++this.organizationGeneration;

      this.accounts.set([]);
      this.customers.set([]);
      this.products.set([]);
      this.page.set(1);
      this.totalCount.set(0);
      this.customerIdDraft = '';
      this.depositProductIdDraft = '';
      this.branchIdDraft = this.branchOptions.assignedBranchId();
      this.pageError.set(null);
      this.optionsError.set(null);
      this.actionError.set(null);
      this.successMessage.set(null);
      this.reviewNotesByAccount.set({});
      this.isLoading.set(false);
      this.isLoadingOptions.set(false);
      this.isOpening.set(false);
      this.processingAccountId.set(null);

      if (!organizationId || !canRead) return;
      this.branchOptions.load();
      if (this.isIndexPage) this.loadAccounts(generation, 1);
      if (!this.isIndexPage && canOpen) this.loadOptions(generation);
    });
  }

  protected changePage(page: number): void {
    if (page === this.page()) return;
    this.page.set(page);
    this.loadAccounts(this.organizationGeneration, page);
  }

  protected openAccount(form: NgForm): void {
    if (form.invalid || !this.canOpenAccounts() || this.isOpening()) {
      form.control.markAllAsTouched();
      return;
    }

    const generation = this.organizationGeneration;
    this.actionError.set(null);
    this.successMessage.set(null);
    this.isOpening.set(true);
    this.api.open(
      this.customerIdDraft,
      this.depositProductIdDraft,
      this.branchIdDraft,
    ).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.isOpening.set(false);
      }),
    ).subscribe({
      next: (account) => {
        if (generation !== this.organizationGeneration) return;
        void this.router.navigateByUrl('/deposit-accounts/index');
      },
      error: (error: unknown) => {
        if (generation !== this.organizationGeneration) return;
        if (error instanceof HttpErrorResponse && error.status === 409) {
          this.actionError.set('The account decision could not be applied. Refreshing the queue.');
          this.loadAccounts(generation, this.page());
          return;
        }
        this.actionError.set(this.describeError(error));
      },
    });
  }

  protected async decideAccount(
    account: DepositAccount,
    decision: DepositAccountDecision,
  ): Promise<void> {
    if (!this.canApproveAccounts() ||
        account.status !== DepositAccountStatus.PendingApproval ||
        this.processingAccountId()) {
      return;
    }
    if (account.createdById === this.currentUserId()) {
      this.actionError.set(
        'The account opener cannot approve or reject this account. Ask another authorized staff member.',
      );
      return;
    }

    const approved = decision === DepositAccountDecision.Approved;
    const notes = approved
      ? await this.feedback.requestText(
          'Approve deposit account?',
          `Approve opening for ${account.customerName} using ${account.depositProductName}?`,
          'Decision notes',
          'Enter approval notes',
          'Approve account',
          true,
        )
      : await this.feedback.requestText(
          'Reject deposit account?',
          `Reject opening for ${account.customerName} using ${account.depositProductName}?`,
          'Rejection reason',
          'Enter rejection reason',
          'Reject account',
          true,
        );
    if (notes === null) return;

    const generation = this.organizationGeneration;
    this.processingAccountId.set(account.id);
    this.actionError.set(null);
    this.successMessage.set(null);
    this.api.recordOpeningDecision(account.id, decision, notes).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.processingAccountId.set(null);
      }),
    ).subscribe({
      next: (updated) => {
        if (generation !== this.organizationGeneration) return;
        this.accounts.update((accounts) => accounts.map((item) => item.id === updated.id ? updated : item));
        this.reviewNotesByAccount.update((items) => {
          const remaining = { ...items };
          delete remaining[account.id];
          return remaining;
        });
        this.successMessage.set(
          decision === DepositAccountDecision.Approved
            ? 'Deposit account opening approved.'
            : 'Deposit account opening rejected.',
        );
      },
      error: (error: unknown) => {
        if (generation !== this.organizationGeneration) return;
        if (error instanceof HttpErrorResponse && error.status === 409) {
          this.actionError.set(this.describeError(error));
          if (typeof error.error === 'string' &&
              (error.error.includes('no longer pending') ||
               error.error.includes('changed concurrently'))) {
            this.loadAccounts(generation, this.page());
          }
          return;
        }
        this.actionError.set(this.describeError(error));
      },
    });
  }

  protected customerName(customer: CustomerSummary): string {
    if (customer.customerType === CustomerType.Organization) {
      return customer.organizationName || 'Unnamed organization';
    }
    return [customer.firstName, customer.lastName].filter(Boolean).join(' ') || 'Unnamed customer';
  }

  protected selectedProduct(): DepositProduct | null {
    return this.products().find((product) => product.id === this.depositProductIdDraft) ?? null;
  }

  protected statusLabel(status: DepositAccountStatus): string {
    switch (status) {
      case DepositAccountStatus.PendingApproval: return 'Pending approval';
      case DepositAccountStatus.Active: return 'Active';
      case DepositAccountStatus.Declined: return 'Declined';
      default: return 'Unknown';
    }
  }

  private loadAccounts(generation: number, page: number): void {
    this.isLoading.set(true);
    this.api.listPage(page, this.pageSize).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.isLoading.set(false);
      }),
    ).subscribe({
      next: (result) => {
        if (generation !== this.organizationGeneration) return;
        this.accounts.set(result.items);
        this.totalCount.set(result.totalCount);
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.pageError.set(this.describeError(error));
      },
    });
  }

  private loadOptions(generation: number): void {
    this.isLoadingOptions.set(true);
    forkJoin({
      customers: this.customersApi.list(),
      products: this.productsApi.list(),
    }).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.isLoadingOptions.set(false);
      }),
    ).subscribe({
      next: ({ customers, products }) => {
        if (generation !== this.organizationGeneration) return;
        this.customers.set(customers);
        this.products.set(products);
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.optionsError.set(this.describeError(error));
      },
    });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 0) return 'The server could not be reached. Check the connection and try again.';
      if (error.status === 403) return 'Your role does not have the required deposit-account permissions.';
      if (error.status === 409 && typeof error.error === 'string') return error.error;
      if (error.status >= 500) return 'The server could not complete the request. Try again later.';
      if (typeof error.error === 'string' && error.error.trim()) return error.error;
    }
    return 'The request could not be completed. Try again.';
  }
}
