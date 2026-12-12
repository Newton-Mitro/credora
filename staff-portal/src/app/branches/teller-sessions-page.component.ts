import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { PaginationComponent } from '../shared/pagination.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { Branch, BranchesApiService } from './branches-api.service';
import { BranchBusinessDay, BranchBusinessDaysApiService } from './branch-business-days-api.service';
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
  imports: [DatePipe, FormsModule, PaginationComponent, SelectFieldComponent, TextFieldComponent],
  templateUrl: './teller-sessions-page.component.html',
})
export class TellerSessionsPageComponent {
  private readonly auth = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly branchesApi = inject(BranchesApiService);
  private readonly businessDaysApi = inject(BranchBusinessDaysApiService);
  private readonly api = inject(TellerSessionsApiService);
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
  protected readonly openBusinessDays = signal<BranchBusinessDay[]>([]);
  protected readonly openBusinessDayOptions = computed(() =>
    this.openBusinessDays().map((day) => ({
      value: day.id,
      label: `${day.branchCode} — ${day.branchName} · ${day.businessDate}`,
    })),
  );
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
      label: `${session.branchCode} · ${session.businessDate} · ${session.expectedClosingCash} ${session.currencyCode}`,
    })),
  );
  protected destinationSessionOptions() {
    return this.destinationSessions().map((session) => ({
      value: session.id,
      label: `${session.tellerUserId} · ${session.expectedClosingCash} ${session.currencyCode}`,
    }));
  }
  protected readonly sessions = signal<TellerSession[]>([]);
  protected readonly transfers = signal<TellerCashTransfer[]>([]);
  protected readonly cashTransactions = signal<DepositCashTransaction[]>([]);
  protected readonly depositAccounts = signal<DepositAccount[]>([]);
  protected readonly depositAccountOptions = computed(() =>
    this.depositAccounts().map((account) => ({
      value: account.id,
      label: `${account.accountReference} · ${account.customerName} · ${account.currentBalance} ${account.currencyCode}`,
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
  protected readonly closeFormSessionId = signal<string | null>(null);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);
  protected readonly canOpen = this.auth.hasActiveOrganizationPermission('branches.teller-sessions.open');
  protected readonly canClose = this.auth.hasActiveOrganizationPermission('branches.teller-sessions.close');
  protected readonly canReadSessions = this.auth.hasActiveOrganizationPermission('branches.read') &&
    (
      this.auth.hasActiveOrganizationPermission('branches.teller-sessions.read') ||
      this.auth.hasActiveOrganizationPermission('branches.teller-sessions.open') ||
      this.auth.hasActiveOrganizationPermission('branches.teller-sessions.close') ||
      this.auth.hasActiveOrganizationPermission('branches.teller-sessions.transfer')
    );
  protected readonly canTransfer = this.auth.hasActiveOrganizationPermission('branches.teller-sessions.transfer');
  protected readonly canRecordCashTransaction = this.auth.hasActiveOrganizationPermission('branches.teller-cash-transactions.record');
  protected readonly canApproveCashTransactions = this.auth.hasActiveOrganizationPermission('branches.teller-cash-transactions.approve');
  protected readonly DepositCashTransactionType = DepositCashTransactionType;
  protected readonly DepositCashTransactionStatus = DepositCashTransactionStatus;
  protected readonly currentUserId = this.auth.currentUser()?.id;
  protected selectedBranchId = '';
  protected selectedBusinessDayId = '';
  protected openingCash = '0';
  protected closingCash = '';
  protected varianceReason = '';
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
    this.loadBranches();
  }

  protected loadBranches(): void {
    this.branchesApi.list().subscribe({
      next: (branches) => {
        this.branches.set(branches);
        if (this.activeOperation() === 'cash-transactions' && this.canRecordCashTransaction) {
          this.loadDepositAccounts();
        }
        if (this.activeOperation() === 'sessions' && this.canOpen) this.loadOpenBusinessDays();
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
    this.api.listPage(this.page(), this.pageSize, this.selectedBranchId)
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
    if (this.activeOperation() === 'transfers') this.loadTransfers();
    if (this.activeOperation() === 'cash-transactions') this.loadCashTransactions();
  }

  protected loadTransfers(): void {
    this.api.listCashTransfersPage(
      this.transferPage(),
      this.transferPageSize,
      this.selectedBranchId,
    ).subscribe({
      next: (result) => {
        this.transfers.set(result.items);
        this.transferTotalCount.set(result.totalCount);
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected loadOpenBusinessDays(): void {
    this.businessDaysApi.listPage(1, 100, this.selectedBranchId).subscribe({
      next: (result) => this.openBusinessDays.set(result.items.filter((day) => !day.isClosed)),
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected changeBranch(): void {
    this.page.set(1);
    this.transferPage.set(1);
    this.cashTransactionPage.set(1);
    this.selectedBusinessDayId = '';
    if (this.activeOperation() === 'sessions') this.loadOpenBusinessDays();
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
    this.successMessage.set(null);
    this.cashTransactionsApi.create(
      source.id,
      this.selectedDepositAccountId,
      this.cashTransactionType,
      this.cashTransactionAmount.trim(),
      crypto.randomUUID(),
      this.cashTransactionNotes.trim(),
    ).pipe(finalize(() => this.saving.set(false))).subscribe({
      next: () => {
        this.successMessage.set('Cash transaction submitted for a different staff member to approve.');
        this.cashTransactionAmount = '';
        this.cashTransactionNotes = '';
        this.load();
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected resolveCashTransaction(
    transaction: DepositCashTransaction,
    action: 'approve' | 'reject',
  ): void {
    if (transaction.status !== DepositCashTransactionStatus.PendingApproval ||
        transaction.recordedById === this.currentUserId ||
        this.cashTransactionActionId()) return;

    let request = this.cashTransactionsApi.approve(transaction.id);
    if (action === 'reject') {
      const reason = window.prompt('Enter a reason for rejecting this transaction:')?.trim();
      if (!reason) return;
      request = this.cashTransactionsApi.reject(transaction.id, reason);
    } else if (!window.confirm('Approve and post this cash transaction to the general ledger?')) {
      return;
    }

    this.cashTransactionActionId.set(transaction.id);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    request.pipe(finalize(() => this.cashTransactionActionId.set(null))).subscribe({
      next: () => {
        this.successMessage.set(action === 'approve' ? 'Cash transaction approved and posted.' : 'Cash transaction rejected.');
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
    this.successMessage.set(null);
    this.api.createCashTransfer(
      this.fromTellerSessionId,
      this.toTellerSessionId,
      this.transferAmount.trim(),
      this.transferReason.trim(),
    )
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.successMessage.set('Cash transfer requested. It will affect session balances after the receiving teller accepts it.');
          this.transferAmount = '';
          this.transferReason = '';
          this.load();
        },
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
  }

  protected resolveTransfer(transfer: TellerCashTransfer, action: 'accept' | 'cancel'): void {
    if (transfer.status !== 'Pending' || this.transferActionId()) return;
    if (action === 'accept' && transfer.toTellerUserId !== this.currentUserId) return;
    if (action === 'cancel' && transfer.fromTellerUserId !== this.currentUserId) return;
    if (!window.confirm(`${action === 'accept' ? 'Accept' : 'Cancel'} this cash transfer?`)) return;

    this.transferActionId.set(transfer.id);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    const request = action === 'accept'
      ? this.api.acceptCashTransfer(transfer.id)
      : this.api.cancelCashTransfer(transfer.id);
    request.pipe(finalize(() => this.transferActionId.set(null))).subscribe({
      next: () => {
        this.successMessage.set(`Cash transfer ${action === 'accept' ? 'accepted' : 'cancelled'}.`);
        this.load();
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected open(form: NgForm): void {
    if (form.invalid || !this.selectedBusinessDayId || this.saving()) {
      form.control.markAllAsTouched();
      if (!this.selectedBusinessDayId) {
        this.errorMessage.set('Choose an open branch business day.');
      }
      return;
    }

    this.saving.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.api.open(this.selectedBusinessDayId, this.openingCash.trim())
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.successMessage.set('Teller session opened.');
          this.openingCash = '0';
          this.load();
        },
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
  }

  protected beginClose(session: TellerSession): void {
    if (session.isClosed || session.tellerUserId !== this.currentUserId || this.closingId()) return;
    this.closeFormSessionId.set(
      this.closeFormSessionId() === session.id ? null : session.id,
    );
    this.closingCash = session.expectedClosingCash;
    this.varianceReason = '';
  }

  protected close(session: TellerSession): void {
    if (session.isClosed || session.tellerUserId !== this.currentUserId || this.closingId()) return;
    if (!window.confirm(`Close your teller session for ${session.branchName} on ${session.businessDate}?`)) return;

    this.closingId.set(session.id);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.api.close(session.id, this.closingCash.trim(), this.varianceReason.trim())
      .pipe(finalize(() => this.closingId.set(null)))
      .subscribe({
        next: () => {
          this.successMessage.set('Teller session closed and cash count recorded.');
          this.closeFormSessionId.set(null);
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
