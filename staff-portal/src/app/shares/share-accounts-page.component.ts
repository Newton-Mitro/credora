import { DecimalPipe, DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { EMPTY, expand, finalize, reduce } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { TellerSession, TellerSessionsApiService } from '../branches/teller-sessions-api.service';
import { IdentifierDisplayComponent } from '../shared/identifier-display.component';
import { compactIdentifier } from '../shared/identifier-utils';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { PaginationComponent } from '../shared/pagination.component';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { UserFeedbackService } from '../shared/user-feedback.service';
import { PagedResult } from '../shared/pagination';
import {
  ShareAccount,
  ShareAccountOpenOptions,
  ShareAccountsApiService,
  SharePurchaseOptions,
  SharePurchaseStatus,
  SharePurchaseTransaction,
} from './share-accounts-api.service';

const ACCOUNT_PAGE_SIZE = 100;

@Component({
  selector: 'app-share-accounts-page',
  imports: [
    DatePipe,
    DecimalPipe,
    FormsModule,
    IdentifierDisplayComponent,
    PaginationComponent,
    SelectFieldComponent,
    TextFieldComponent,
  ],
  templateUrl: './share-accounts-page.component.html',
})
export class ShareAccountsPageComponent {
  private readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly api = inject(ShareAccountsApiService);
  private readonly tellerSessionsApi = inject(TellerSessionsApiService);
  private readonly feedback = inject(UserFeedbackService);
  protected readonly currentUserId = this.auth.currentUser()?.id;

  protected readonly canRead = computed(() =>
    this.auth.hasActiveOrganizationPermission('share-accounts.read') &&
    this.auth.hasActiveOrganizationPermission('members.read') &&
    this.auth.hasActiveOrganizationPermission('customers.read'),
  );
  protected readonly canPurchase = computed(() =>
    this.auth.hasActiveOrganizationPermission('share-accounts.purchase') &&
    this.canRead(),
  );
  protected readonly canOpen = computed(() =>
    this.auth.hasActiveOrganizationPermission('share-accounts.open') &&
    this.canRead() &&
    (this.auth.hasActiveOrganizationPermission('share-products.read') ||
      this.auth.hasActiveOrganizationPermission('share-products.manage')),
  );
  protected readonly canApprove = computed(() =>
    this.auth.hasActiveOrganizationPermission('share-accounts.approve'),
  );
  protected readonly accounts = signal<ShareAccount[]>([]);
  protected readonly transactions = signal<SharePurchaseTransaction[]>([]);
  protected readonly openOptions = signal<ShareAccountOpenOptions | null>(null);
  protected readonly options = signal<SharePurchaseOptions | null>(null);
  protected readonly tellerSessions = signal<TellerSession[]>([]);
  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly actionId = signal<string | null>(null);
  protected readonly errorMessage = signal('');
  protected readonly page = signal(1);
  protected readonly pageSize = DEFAULT_PAGE_SIZE;
  protected readonly totalCount = signal(0);
  protected readonly openMemberOptions = computed(() =>
    (this.openOptions()?.members ?? []).map((member) => ({
      value: member.id,
      label: `${compactIdentifier(member.memberNumber)} · ${member.customerName}`,
    })),
  );
  protected readonly openProductOptions = computed(() =>
    (this.openOptions()?.products ?? [])
      .filter((product) => !this.accounts().some((account) =>
        account.memberId === this.selectedMemberId && account.shareProductId === product.id,
      ))
      .map((product) => ({
        value: product.id,
        label: `${product.name} · ${product.unitValue} ${product.currencyCode}/unit`,
      })),
  );
  protected readonly purchaseAccountOptions = computed(() =>
    (this.options()?.accounts ?? []).map((account) => ({
      value: account.id,
      label: `${compactIdentifier(account.accountReference)} · ${compactIdentifier(account.memberNumber)} ${account.customerName} · ${account.shareProductName}`,
    })),
  );
  protected readonly tellerSessionOptions = computed(() =>
    this.tellerSessions().map((session) => ({
      value: session.id,
      label: `${session.branchCode} · ${session.businessDate} · ${session.expectedClosingCash} ${session.currencyCode}`,
    })),
  );
  protected readonly purchaseStatuses = SharePurchaseStatus;
  protected selectedMemberId = '';
  protected selectedShareAccountId = '';
  protected selectedShareProductId = '';
  protected selectedTellerSessionId = '';
  protected purchaseUnits = '';
  protected purchaseNotes = '';
  protected rejectionReasons: Record<string, string> = {};

  constructor() {
    this.load();
    if (this.canOpen()) this.loadOpenOptions();
    if (this.canPurchase()) this.loadPurchaseOptions();
  }

  protected selectedPurchaseAccount() {
    return this.options()?.accounts.find((account) => account.id === this.selectedShareAccountId) ?? null;
  }

  protected openAccount(form: NgForm): void {
    if (form.invalid || this.saving()) {
      form.control.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    this.errorMessage.set('');
    this.api.openAccount(this.selectedMemberId, this.selectedShareProductId)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.feedback.success('Share account opened. Record cash purchases as separate transactions.');
          form.resetForm();
          this.selectedMemberId = '';
          this.selectedShareProductId = '';
          this.load(1);
          if (this.canPurchase()) this.loadPurchaseOptions();
        },
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
  }

  protected load(page = this.page()): void {
    if (!this.canRead()) {
      this.loading.set(false);
      return;
    }
    this.loading.set(true);
    this.errorMessage.set('');
    this.api.listAccountsPage(1, ACCOUNT_PAGE_SIZE)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        expand((result) =>
          result.page < Math.ceil(result.totalCount / ACCOUNT_PAGE_SIZE)
            ? this.api.listAccountsPage(result.page + 1, ACCOUNT_PAGE_SIZE)
            : EMPTY,
        ),
        reduce((items, result) => [...items, ...result.items], [] as ShareAccount[]),
      )
      .subscribe({
        next: (accounts) => this.accounts.set(accounts),
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
    this.api.listTransactionsPage(page, this.pageSize).pipe(
      takeUntilDestroyed(this.destroyRef),
      finalize(() => this.loading.set(false)),
    ).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (result) => {
        this.transactions.set(result.items);
        this.totalCount.set(result.totalCount);
        this.page.set(result.page);
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected changePage(page: number): void {
    this.load(page);
  }

  protected createPurchase(form: NgForm): void {
    if (form.invalid || this.saving()) {
      form.control.markAllAsTouched();
      return;
    }
    this.saving.set(true);
    this.errorMessage.set('');
    this.api.createPurchase(
      this.selectedShareAccountId,
      this.selectedTellerSessionId,
      this.purchaseUnits.trim(),
      this.purchaseNotes.trim(),
      crypto.randomUUID(),
    ).pipe(finalize(() => this.saving.set(false))).subscribe({
      next: () => {
        this.feedback.success('Share purchase recorded and submitted for independent approval.');
        this.purchaseUnits = '';
        this.purchaseNotes = '';
        form.resetForm();
        this.selectedShareAccountId = '';
        this.selectedTellerSessionId = '';
        this.load(1);
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected async resolvePurchase(
    purchase: SharePurchaseTransaction,
    action: 'approve' | 'reject',
  ): Promise<void> {
    if (
      purchase.status !== SharePurchaseStatus.PendingApproval ||
      purchase.recordedById === this.currentUserId ||
      this.actionId()
    ) return;
    const reason = this.rejectionReasons[purchase.id]?.trim() ?? '';
    if (action === 'reject' && !reason) {
      this.errorMessage.set('Enter a reason before rejecting a share purchase.');
      return;
    }
    if (!await this.feedback.confirm(
      `${action === 'approve' ? 'Approve' : 'Reject'} share purchase?`,
      action === 'approve'
        ? `Post ${purchase.amount} ${purchase.currencyCode} to teller cash and member share capital.`
        : 'Reject this pending share purchase?',
      `${action === 'approve' ? 'Approve' : 'Reject'} purchase`,
    )) return;

    this.actionId.set(purchase.id);
    this.errorMessage.set('');
    const request = action === 'approve'
      ? this.api.approvePurchase(purchase.id)
      : this.api.rejectPurchase(purchase.id, reason);
    request.pipe(finalize(() => this.actionId.set(null))).subscribe({
      next: () => {
        this.feedback.success(action === 'approve' ? 'Share purchase approved and posted.' : 'Share purchase rejected.');
        delete this.rejectionReasons[purchase.id];
        this.load();
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected statusLabel(status: SharePurchaseStatus): string {
    switch (status) {
      case SharePurchaseStatus.PendingApproval: return 'Pending approval';
      case SharePurchaseStatus.Posted: return 'Posted';
      case SharePurchaseStatus.Rejected: return 'Rejected';
      default: return 'Unknown';
    }
  }

  protected setRejectionReason(id: string, value: string): void {
    this.rejectionReasons[id] = value;
  }

  private loadOpenOptions(): void {
    this.api.openOptions().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (options) => this.openOptions.set(options),
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  private loadPurchaseOptions(): void {
    this.api.purchaseOptions().pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (options) => this.options.set(options),
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
    this.tellerSessionsApi.listPage(
      1,
      100,
      this.auth.activeOrganizationBranchId() ?? '',
    ).pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: (result: PagedResult<TellerSession>) => this.tellerSessions.set(
        result.items.filter((session) =>
          !session.isClosed && session.tellerUserId === this.currentUserId,
        ),
      ),
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (typeof error.error === 'string' && error.error.trim()) return error.error;
      if (typeof error.error?.detail === 'string' && error.error.detail.trim()) return error.error.detail;
    }
    return 'The request could not be completed. Please try again.';
  }
}
