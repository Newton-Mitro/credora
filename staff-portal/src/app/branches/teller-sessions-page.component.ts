import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { compactIdentifier } from '../shared/identifier-utils';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { PaginationComponent } from '../shared/pagination.component';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { UserFeedbackService } from '../shared/user-feedback.service';
import { Branch, BranchesApiService } from './branches-api.service';
import {
  DepositCashTransaction,
  DepositCashTransactionStatus,
  DepositCashTransactionType,
  DepositCashTransactionsApiService,
} from './deposit-cash-transactions-api.service';
import {
  DepositAccount,
  DepositAccountStatus,
  DepositAccountsApiService,
} from '../deposits/deposit-accounts-api.service';
import { DepositProductType } from '../deposits/deposit-products-api.service';
import {
  TellerCashTransfer,
  TellerSession,
  TellerSessionsApiService,
} from './teller-sessions-api.service';

@Component({
  selector: 'app-teller-sessions-page',
  imports: [DatePipe, FormsModule, PaginationComponent, RouterLink, SelectFieldComponent],
  templateUrl: './teller-sessions-page.component.html',
})
export class TellerSessionsPageComponent {
  protected readonly auth = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly branchesApi = inject(BranchesApiService);
  private readonly api = inject(TellerSessionsApiService);
  private readonly feedback = inject(UserFeedbackService);
  private readonly cashTransactionsApi = inject(DepositCashTransactionsApiService);
  private readonly depositAccountsApi = inject(DepositAccountsApiService);
  protected readonly activeOperation = signal<'sessions' | 'transfers' | 'cash-transactions'>('sessions');
  protected readonly pageTitle = computed(() => {
    switch (this.activeOperation()) {
      case 'sessions': return 'Teller sessions';
      case 'transfers': return 'Cash transfers';
      case 'cash-transactions': return 'Cash transactions';
    }
  });
  protected readonly pageDescription = computed(() => {
    switch (this.activeOperation()) {
      case 'sessions': return 'Open a teller session against an open branch day and close your own session when finished.';
      case 'transfers': return 'Request, accept, or cancel cash transfers between tellers on the same branch business day.';
      case 'cash-transactions': return 'Record deposits and withdrawals, then review and approve pending cash transactions.';
    }
  });
  protected readonly branches = signal<Branch[]>([]);
  protected readonly branchOptions = computed(() => [
    { value: '', label: 'All branches' },
    ...this.branches().map((branch) => ({
      value: branch.id,
      label: `${branch.code} — ${branch.name}`,
    })),
  ]);
  protected readonly sourceSessionOptions = computed(() =>
    this.sourceSessions().map((session) => ({
      value: session.id,
      label: `${this.tellerLabel(session)} · ${session.branchCode} · ${session.businessDate} · ${session.expectedClosingCash} ${session.currencyCode}`,
    })),
  );
  protected destinationSessionOptions() {
    return this.destinationSessions().map((session) => {
      return {
        value: session.id,
        label: `${this.tellerLabel(session)} · ${session.expectedClosingCash} ${session.currencyCode}`,
      };
    });
  }
  protected readonly sessions = signal<TellerSession[]>([]);
  protected readonly transfers = signal<TellerCashTransfer[]>([]);
  protected readonly cashTransactions = signal<DepositCashTransaction[]>([]);
  protected readonly depositAccounts = signal<DepositAccount[]>([]);
  protected readonly depositAccountOptions = computed(() =>
    this.depositAccounts().map((account) => ({
      value: account.id,
      label: `${compactIdentifier(account.accountReference)} · ${account.customerName} · ${account.currentBalance} ${account.currencyCode}`,
    })),
  );
  protected readonly cashTransactionTypeOptions = [
    { value: DepositCashTransactionType.Deposit, label: 'Deposit' },
    { value: DepositCashTransactionType.Withdrawal, label: 'Withdrawal' },
  ];
  protected readonly page = signal(1);
  protected readonly pageSize = DEFAULT_PAGE_SIZE;
  protected readonly totalCount = signal(0);
  protected readonly transferPage = signal(1);
  protected readonly transferTotalCount = signal(0);
  protected readonly transferPageSize = DEFAULT_PAGE_SIZE;
  protected readonly cashTransactionPage = signal(1);
  protected readonly cashTransactionTotalCount = signal(0);
  protected readonly cashTransactionPageSize = DEFAULT_PAGE_SIZE;
  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly closingId = signal<string | null>(null);
  protected readonly transferActionId = signal<string | null>(null);
  protected readonly cashTransactionActionId = signal<string | null>(null);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly canOpen = this.auth.hasActiveOrganizationPermission('branches.teller-sessions.open');
  protected readonly canClose = this.auth.hasActiveOrganizationPermission('branches.teller-sessions.close');
  protected readonly canReadSessions = this.auth.hasActiveOrganizationPermission('branches.read') &&
    (
      this.auth.hasActiveOrganizationPermission('branches.teller-sessions.read') ||
      this.auth.hasActiveOrganizationPermission('branches.teller-sessions.open') ||
      this.auth.hasActiveOrganizationPermission('branches.teller-sessions.close') ||
      this.auth.hasActiveOrganizationPermission('branches.teller-sessions.transfer')
    );
  protected readonly canManageBranches = this.auth.hasActiveOrganizationPermission('branches.manage');
  protected readonly canTransfer = this.auth.hasActiveOrganizationPermission('branches.teller-sessions.transfer');
  protected readonly canRecordCashTransaction = this.auth.hasActiveOrganizationPermission('branches.teller-cash-transactions.record');
  protected readonly canApproveCashTransactions = this.auth.hasActiveOrganizationPermission('branches.teller-cash-transactions.approve');
  protected readonly DepositCashTransactionType = DepositCashTransactionType;
  protected readonly DepositCashTransactionStatus = DepositCashTransactionStatus;
  protected readonly currentUserId = this.auth.currentUser()?.id;
  protected selectedBranchId = this.auth.activeOrganizationBranchId() ?? '';
  protected fromTellerSessionId = '';
  protected toTellerSessionId = '';
  protected transferAmount = '';
  protected transferReason = '';
  protected selectedDepositAccountId = '';
  protected cashTransactionType = DepositCashTransactionType.Deposit;
  protected cashTransactionAmount = '';
  protected cashTransactionNotes = '';
  protected depositAccountSearch = '';

  constructor() {
    const operation = this.route.snapshot.data['operation'];
    if (operation === 'transfers' || operation === 'cash-transactions') {
      this.activeOperation.set(operation);
    }
    if (this.activeOperation() === 'sessions') {
      const successMessage = window.history.state?.successMessage;
      if (typeof successMessage === 'string') this.feedback.success(successMessage);
    }
    this.loadBranches();
  }

  protected loadBranches(): void {
    this.branchesApi.list().subscribe({
      next: (branches) => {
        this.branches.set(branches);
        if (
          this.activeOperation() === 'cash-transactions' &&
          this.route.snapshot.data['operationPage'] === 'create' &&
          this.canRecordCashTransaction
        ) {
          this.loadDepositAccounts();
        }
        this.load();
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.errorMessage.set(this.describeError(error));
      },
    });
  }

  protected load(): void {
    this.loading.set(true);
    this.errorMessage.set(null);
    this.api.listPage(
      this.page(),
      this.pageSize,
      this.selectedBranchId,
      this.canManageBranches && !this.selectedBranchId,
    )
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result) => {
          this.sessions.set(result.items);
          this.totalCount.set(result.totalCount);
          const ownOpenSession = result.items.find(
            (session) => !session.isClosed && session.tellerUserId === this.currentUserId,
          );
          this.fromTellerSessionId = ownOpenSession?.id ?? '';
          if (!this.destinationSessions().some((session) => session.id === this.toTellerSessionId)) {
            this.toTellerSessionId = '';
          }
        },
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
    const isCreatePage = this.route.snapshot.data['operationPage'] === 'create';
    if (this.activeOperation() === 'transfers' && !isCreatePage) this.loadTransfers();
    if (this.activeOperation() === 'cash-transactions' && !isCreatePage) this.loadCashTransactions();
  }

  protected loadTransfers(): void {
    this.api.listCashTransfersPage(
      this.transferPage(),
      this.transferPageSize,
      this.selectedBranchId,
      this.canManageBranches && !this.selectedBranchId,
    ).subscribe({
      next: (result) => {
        this.transfers.set(result.items);
        this.transferTotalCount.set(result.totalCount);
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected changeBranch(): void {
    this.page.set(1);
    this.transferPage.set(1);
    this.cashTransactionPage.set(1);
    this.load();
  }

  protected changePage(page: number): void {
    this.page.set(page);
    this.load();
  }

  protected changeTransferPage(page: number): void {
    this.transferPage.set(page);
    this.loadTransfers();
  }

  protected changeCashTransactionPage(page: number): void {
    this.cashTransactionPage.set(page);
    this.loadCashTransactions();
  }

  protected searchDepositAccounts(): void {
    this.loadDepositAccounts();
  }

  protected sourceSessions(): TellerSession[] {
    return this.sessions().filter(
      (session) => !session.isClosed && session.tellerUserId === this.currentUserId,
    );
  }

  protected destinationSessions(): TellerSession[] {
    const source = this.sessions().find((session) => session.id === this.fromTellerSessionId);
    if (!source) return [];
    return this.sessions().filter(
      (session) =>
        !session.isClosed &&
        session.id !== source.id &&
        session.branchBusinessDayId === source.branchBusinessDayId &&
        session.currencyCode === source.currencyCode,
    );
  }

  private tellerLabel(session: TellerSession): string {
    const displayName = session.tellerDisplayName?.trim();
    return displayName && displayName !== session.tellerUserId
      ? `${displayName} (${session.tellerUserId.slice(0, 8)})`
      : session.tellerUserId;
  }

  protected changeSourceSession(): void {
    this.toTellerSessionId = '';
  }

  protected createCashTransaction(form: NgForm): void {
    const source = this.sessions().find((session) => session.id === this.fromTellerSessionId);
    if (form.invalid || !source || !this.selectedDepositAccountId || this.saving()) {
      form.control.markAllAsTouched();
      if (!source) this.errorMessage.set('Open your teller session before recording a cash transaction.');
      return;
    }

    this.saving.set(true);
    this.errorMessage.set(null);
    this.cashTransactionsApi.create(
      source.id,
      this.selectedDepositAccountId,
      this.cashTransactionType,
      this.cashTransactionAmount.trim(),
      crypto.randomUUID(),
      this.cashTransactionNotes.trim(),
    ).pipe(finalize(() => this.saving.set(false))).subscribe({
      next: () => {
        this.feedback.success('Cash transaction submitted for a different staff member to approve.');
        void this.router.navigateByUrl('/branches/teller-cash-transactions/index');
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected async resolveCashTransaction(
    transaction: DepositCashTransaction,
    action: 'approve' | 'reject',
  ): Promise<void> {
    if (transaction.status !== DepositCashTransactionStatus.PendingApproval ||
        transaction.recordedById === this.currentUserId ||
        this.cashTransactionActionId()) return;

    let request = this.cashTransactionsApi.approve(transaction.id);
    if (action === 'reject') {
      const reason = await this.feedback.requestReason(
        'Reject cash transaction?',
        'Enter the reason for rejecting this transaction',
      );
      if (!reason) return;
      request = this.cashTransactionsApi.reject(transaction.id, reason);
    } else if (!await this.feedback.confirm(
      'Approve cash transaction?',
      'This will post the transaction to the general ledger.',
      'Approve and post',
    )) {
      return;
    }

    this.cashTransactionActionId.set(transaction.id);
    this.errorMessage.set(null);
    request.pipe(finalize(() => this.cashTransactionActionId.set(null))).subscribe({
      next: () => {
        this.feedback.success(action === 'approve' ? 'Cash transaction approved and posted.' : 'Cash transaction rejected.');
        this.load();
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected transactionTypeLabel(type: DepositCashTransactionType): string {
    return type === DepositCashTransactionType.Deposit ? 'Deposit' : 'Withdrawal';
  }

  protected transactionStatusLabel(status: DepositCashTransactionStatus): string {
    switch (status) {
      case DepositCashTransactionStatus.PendingApproval: return 'Pending approval';
      case DepositCashTransactionStatus.Posted: return 'Posted';
      case DepositCashTransactionStatus.Rejected: return 'Rejected';
    }
  }

  protected createTransfer(form: NgForm): void {
    if (form.invalid || this.saving()) {
      form.control.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.errorMessage.set(null);
    this.api.createCashTransfer(
      this.fromTellerSessionId,
      this.toTellerSessionId,
      this.transferAmount.trim(),
      this.transferReason.trim(),
    )
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.feedback.success('Cash transfer requested. It will affect session balances after the receiving teller accepts it.');
          this.transferAmount = '';
          this.transferReason = '';
          void this.router.navigateByUrl('/branches/teller-transfers/index');
        },
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
  }

  protected async resolveTransfer(transfer: TellerCashTransfer, action: 'accept' | 'cancel'): Promise<void> {
    if (transfer.status !== 'Pending' || this.transferActionId()) return;
    if (action === 'accept' && transfer.toTellerUserId !== this.currentUserId) return;
    if (action === 'cancel' && transfer.fromTellerUserId !== this.currentUserId) return;
    if (!await this.feedback.confirm(
      `${action === 'accept' ? 'Accept' : 'Cancel'} cash transfer?`,
      action === 'accept'
        ? 'Accept this transfer and update the teller session balances.'
        : 'Cancel this pending cash transfer?',
      `${action === 'accept' ? 'Accept' : 'Cancel'} transfer`,
    )) return;

    this.transferActionId.set(transfer.id);
    this.errorMessage.set(null);
    const request = action === 'accept'
      ? this.api.acceptCashTransfer(transfer.id)
      : this.api.cancelCashTransfer(transfer.id);
    request.pipe(finalize(() => this.transferActionId.set(null))).subscribe({
      next: () => {
        this.feedback.success(`Cash transfer ${action === 'accept' ? 'accepted' : 'cancelled'}.`);
        this.load();
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected async close(session: TellerSession): Promise<void> {
    if (session.isClosed || session.tellerUserId !== this.currentUserId || this.closingId()) return;
    this.closingId.set(session.id);
    let closingDetails: { closingCash: string; varianceReason: string } | null;
    try {
      closingDetails = await this.feedback.requestTellerSessionClose(
        session.branchName,
        session.businessDate,
        session.expectedClosingCash,
        session.currencyCode,
      );
    } catch (error) {
      this.closingId.set(null);
      this.errorMessage.set('The close confirmation could not be opened. Please try again.');
      throw error;
    }
    if (!closingDetails) {
      this.closingId.set(null);
      return;
    }

    this.errorMessage.set(null);
    this.api.close(session.id, closingDetails.closingCash, closingDetails.varianceReason)
      .pipe(finalize(() => this.closingId.set(null)))
      .subscribe({
        next: () => {
          this.feedback.success('Teller session closed and cash count recorded.');
          this.load();
        },
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
  }

  private loadDepositAccounts(): void {
    this.depositAccountsApi.listPage(1, 100, this.depositAccountSearch.trim()).subscribe({
      next: (result) => this.depositAccounts.set(result.items.filter((account) =>
        account.status === DepositAccountStatus.Active &&
        (account.depositProductType === DepositProductType.Savings ||
          account.depositProductType === DepositProductType.SpecialDeposit))),
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  private loadCashTransactions(): void {
    if (!this.canRecordCashTransaction && !this.canApproveCashTransactions) return;
    this.cashTransactionsApi.listPage(
      this.cashTransactionPage(),
      this.cashTransactionPageSize,
      this.selectedBranchId,
      this.canManageBranches && !this.selectedBranchId,
    ).subscribe({
      next: (result) => {
        this.cashTransactions.set(result.items);
        this.cashTransactionTotalCount.set(result.totalCount);
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse && typeof error.error === 'string') {
      return error.error;
    }
    return 'Teller sessions could not be loaded or saved.';
  }
}
