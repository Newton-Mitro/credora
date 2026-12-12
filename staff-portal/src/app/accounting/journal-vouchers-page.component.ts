import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { PaginationComponent } from '../shared/pagination.component';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { SelectFieldComponent, SelectFieldOption } from '../shared/forms/select-field.component';
import { TextareaFieldComponent } from '../shared/forms/textarea-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import {
  ChartAccountType,
  ChartOfAccount,
  ChartOfAccountsApiService,
} from './chart-of-accounts-api.service';
import {
  JournalEntrySide,
  JournalVoucher,
  JournalVoucherStatus,
  JournalVouchersApiService,
} from './journal-vouchers-api.service';

interface JournalVoucherLineDraft {
  chartOfAccountId: string;
  side: JournalEntrySide;
  amount: string;
  description: string;
}

@Component({
  selector: 'app-journal-vouchers-page',
  imports: [FormsModule, PaginationComponent, SelectFieldComponent, TextareaFieldComponent, TextFieldComponent],
  templateUrl: './journal-vouchers-page.component.html',
})
export class JournalVouchersPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(JournalVouchersApiService);
  private readonly chartApi = inject(ChartOfAccountsApiService);
  protected readonly vouchers = signal<JournalVoucher[]>([]);
  protected readonly accounts = signal<ChartOfAccount[]>([]);
  protected readonly page = signal(1);
  protected readonly pageSize = DEFAULT_PAGE_SIZE;
  protected readonly totalCount = signal(0);
  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly postingId = signal<string | null>(null);
  protected readonly reversalSource = signal<JournalVoucher | null>(null);
  protected readonly reversalSaving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);
  protected readonly canManage = signal(
    this.auth.hasActiveOrganizationPermission('accounting.journal-vouchers.manage') &&
      (
        this.auth.hasActiveOrganizationPermission('accounting.chart-of-accounts.read') ||
        this.auth.hasActiveOrganizationPermission('accounting.chart-of-accounts.manage')
      ),
  );
  protected readonly canPost = signal(
    this.auth.hasActiveOrganizationPermission('accounting.journal-vouchers.post'),
  );
  protected readonly draftStatus = JournalVoucherStatus.Draft;
  protected readonly editingId = signal<string | null>(null);
  protected readonly accountOptions = computed<SelectFieldOption[]>(() => [
    { value: '', label: 'Choose a posting-enabled account' },
    ...this.accounts()
      .filter((account) => account.isActive && account.allowDirectPosting)
      .map((account) => ({
        value: account.id,
        label: `${account.code} — ${account.name} (${this.accountTypeLabel(account.accountType)})`,
      })),
  ]);
  protected readonly sideOptions: readonly SelectFieldOption[] = [
    { value: JournalEntrySide.Debit, label: 'Debit' },
    { value: JournalEntrySide.Credit, label: 'Credit' },
  ];
  protected draft = this.createEmptyDraft();
  protected draftLines = this.createEmptyLines();
  protected postingDate = this.localDate();
  protected reversalTransactionDate = this.localDate();
  protected reversalReason = '';
  private readonly postingRequestKeys = new Map<string, string>();

  constructor() {
    this.load();
    if (this.canManage()) this.loadAccounts();
  }

  protected load(): void {
    this.loading.set(true);
    this.errorMessage.set(null);
    this.api.listPage(this.page(), this.pageSize).pipe(finalize(() => this.loading.set(false))).subscribe({
      next: (result) => {
        this.vouchers.set(result.items);
        this.totalCount.set(result.totalCount);
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected changePage(page: number): void {
    this.page.set(page);
    this.load();
  }

  protected addLine(): void {
    if (this.draftLines.length < 100) {
      this.draftLines = [...this.draftLines, this.createEmptyLine()];
    }
  }

  protected removeLine(index: number): void {
    if (this.draftLines.length > 2) {
      this.draftLines = this.draftLines.filter((_, lineIndex) => lineIndex !== index);
    }
  }

  protected debitTotal(): string {
    return this.formatScaledAmount(this.totalForSide(JournalEntrySide.Debit));
  }

  protected creditTotal(): string {
    return this.formatScaledAmount(this.totalForSide(JournalEntrySide.Credit));
  }

  protected isBalanced(): boolean {
    const debits = this.totalForSide(JournalEntrySide.Debit);
    return debits > 0n && debits === this.totalForSide(JournalEntrySide.Credit);
  }

  protected save(form: NgForm): void {
    if (form.invalid || !this.isBalanced() || this.saving()) {
      form.control.markAllAsTouched();
      if (!this.isBalanced()) {
        this.errorMessage.set('Draft voucher debits and credits must balance exactly.');
      }
      return;
    }

    const editingId = this.editingId();
    const payload = {
      transactionDate: this.draft.transactionDate,
      description: this.draft.description.trim(),
      reference: this.draft.reference.trim() || null,
      lines: this.draftLines.map((line) => ({
        chartOfAccountId: line.chartOfAccountId,
        side: line.side,
        amount: line.amount.trim(),
        description: line.description.trim() || null,
      })),
    };

    this.saving.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    const request = editingId
      ? this.api.update(editingId, payload)
      : this.api.create(payload);
    request.pipe(finalize(() => this.saving.set(false))).subscribe({
      next: () => {
        this.successMessage.set(editingId ? 'Draft voucher updated.' : 'Draft voucher created.');
        this.resetEditor(form);
        this.load();
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected edit(voucher: JournalVoucher): void {
    this.editingId.set(voucher.id);
    this.draft = {
      transactionDate: voucher.transactionDate,
      description: voucher.description,
      reference: voucher.reference ?? '',
    };
    this.draftLines = voucher.lines.map((line) => ({
      chartOfAccountId: line.chartOfAccountId,
      side: line.side,
      amount: line.amount,
      description: line.description ?? '',
    }));
    this.errorMessage.set(null);
    this.successMessage.set(null);
  }

  protected discard(voucher: JournalVoucher): void {
    if (!window.confirm(`Discard draft voucher "${voucher.description}"?`)) return;
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.api.discard(voucher.id).subscribe({
      next: () => {
        this.successMessage.set('Draft voucher discarded.');
        if (this.editingId() === voucher.id) {
          this.editingId.set(null);
          this.draft = this.createEmptyDraft();
          this.draftLines = this.createEmptyLines();
        }
        if (this.vouchers().length === 1 && this.page() > 1) this.page.update((value) => value - 1);
        this.load();
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected post(voucher: JournalVoucher): void {
    if (voucher.status !== JournalVoucherStatus.Draft || !this.postingDate || this.postingId()) return;
    if (!window.confirm(`Post "${voucher.description}" to the ledger on ${this.postingDate}? Posted entries cannot be edited.`)) return;

    const idempotencyKey = this.postingRequestKeys.get(voucher.id) ?? window.crypto.randomUUID();
    this.postingRequestKeys.set(voucher.id, idempotencyKey);
    this.postingId.set(voucher.id);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.api.post(voucher.id, {
      postingDate: this.postingDate,
      idempotencyKey,
    }).pipe(finalize(() => this.postingId.set(null))).subscribe({
      next: () => {
        this.postingRequestKeys.delete(voucher.id);
        this.successMessage.set('Voucher posted to the ledger.');
        this.load();
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected startReversal(voucher: JournalVoucher): void {
    if (
      voucher.status !== JournalVoucherStatus.Posted ||
      voucher.reversalVoucherId ||
      this.reversalSaving()
    ) {
      return;
    }
    this.reversalSource.set(voucher);
    this.reversalTransactionDate = this.localDate();
    this.reversalReason = '';
    this.errorMessage.set(null);
    this.successMessage.set(null);
  }

  protected createReversal(form: NgForm): void {
    const source = this.reversalSource();
    if (!source || form.invalid || this.reversalSaving()) {
      form.control.markAllAsTouched();
      return;
    }
    this.reversalSaving.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.api.createReversal(source.id, {
      transactionDate: this.reversalTransactionDate,
      reason: this.reversalReason.trim(),
    }).pipe(finalize(() => this.reversalSaving.set(false))).subscribe({
      next: () => {
        this.reversalSource.set(null);
        this.reversalReason = '';
        this.successMessage.set('Reversal draft created. A different staff member must post it.');
        this.load();
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected cancelReversal(): void {
    this.reversalSource.set(null);
    this.reversalReason = '';
  }

  protected resetEditor(form: NgForm): void {
    this.editingId.set(null);
    this.draft = this.createEmptyDraft();
    this.draftLines = this.createEmptyLines();
    form.form.markAsPristine();
    form.form.markAsUntouched();
  }

  protected accountTypeLabel(accountType: ChartAccountType): string {
    return ChartAccountType[accountType] ?? 'Unknown';
  }

  protected sideLabel(side: JournalEntrySide): string {
    return JournalEntrySide[side] ?? 'Unknown';
  }

  protected statusLabel(status: JournalVoucher['status']): string {
    return status === JournalVoucherStatus.Posted ? 'Posted' : 'Draft';
  }

  protected formatAmount(amount: string, currencyCode: string): string {
    return `${amount} ${currencyCode}`;
  }

  private loadAccounts(): void {
    this.chartApi.list().subscribe({
      next: (accounts) => this.accounts.set(accounts),
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  private createEmptyDraft() {
    return {
      transactionDate: this.localDate(),
      description: '',
      reference: '',
    };
  }

  private createEmptyLines(): JournalVoucherLineDraft[] {
    return [
      { chartOfAccountId: '', side: JournalEntrySide.Debit, amount: '', description: '' },
      { chartOfAccountId: '', side: JournalEntrySide.Credit, amount: '', description: '' },
    ];
  }

  private createEmptyLine(): JournalVoucherLineDraft {
    return { chartOfAccountId: '', side: JournalEntrySide.Debit, amount: '', description: '' };
  }

  private totalForSide(side: JournalEntrySide): bigint {
    return this.draftLines
      .filter((line) => line.side === side)
      .reduce((total, line) => total + this.amountToUnits(line.amount), 0n);
  }

  private amountToUnits(value: string): bigint {
    const match = /^(\d+)(?:\.(\d{0,4}))?$/.exec(value.trim());
    if (!match) return 0n;
    return BigInt(match[1]) * 10000n + BigInt((match[2] ?? '').padEnd(4, '0'));
  }

  private formatScaledAmount(units: bigint): string {
    const whole = units / 10000n;
    const fraction = String(units % 10000n).padStart(4, '0');
    return `${whole}.${fraction}`;
  }

  private localDate(): string {
    const now = new Date();
    const year = now.getFullYear();
    const month = String(now.getMonth() + 1).padStart(2, '0');
    const day = String(now.getDate()).padStart(2, '0');
    return `${year}-${month}-${day}`;
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse && typeof error.error === 'string') {
      return error.error;
    }
    return 'Journal vouchers could not be loaded or saved.';
  }
}
