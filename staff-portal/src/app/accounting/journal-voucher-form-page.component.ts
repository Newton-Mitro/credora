import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { BranchOptionsService } from '../shared/branch-options.service';
import { SelectFieldComponent, SelectFieldOption } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { ChartAccountType, ChartOfAccount, ChartOfAccountsApiService } from './chart-of-accounts-api.service';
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
  selector: 'app-journal-voucher-form-page',
  imports: [FormsModule, RouterLink, SelectFieldComponent, TextFieldComponent],
  templateUrl: './journal-voucher-form-page.component.html',
})
export class JournalVoucherFormPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(JournalVouchersApiService);
  private readonly chartApi = inject(ChartOfAccountsApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  protected readonly branchOptions = inject(BranchOptionsService);
  protected readonly voucherId = this.route.snapshot.paramMap.get('id');
  protected readonly isEditing = computed(() => this.voucherId !== null);
  protected readonly canManage = signal(
    this.auth.hasActiveOrganizationPermission('accounting.journal-vouchers.manage') &&
      (
        this.auth.hasActiveOrganizationPermission('accounting.chart-of-accounts.read') ||
        this.auth.hasActiveOrganizationPermission('accounting.chart-of-accounts.manage')
      ),
  );
  protected readonly accounts = signal<ChartOfAccount[]>([]);
  protected readonly loading = signal(false);
  protected readonly formAvailable = signal(true);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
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

  constructor() {
    if (!this.canManage()) {
      this.formAvailable.set(false);
      return;
    }

    this.loadAccounts();
    this.branchOptions.load();
    if (this.voucherId) {
      this.loading.set(true);
      this.api.get(this.voucherId).pipe(finalize(() => this.loading.set(false))).subscribe({
        next: (voucher) => this.populateDraft(voucher),
        error: (error: unknown) => {
          this.formAvailable.set(false);
          this.errorMessage.set(this.describeError(error));
        },
      });
    }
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

    const payload = {
      branchId: this.draft.branchId,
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
    const request = this.voucherId
      ? this.api.update(this.voucherId, payload)
      : this.api.create(payload);
    request.pipe(finalize(() => this.saving.set(false))).subscribe({
      next: () => this.router.navigate(['/accounting/journal-vouchers']),
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected accountTypeLabel(accountType: ChartAccountType): string {
    return ChartAccountType[accountType] ?? 'Unknown';
  }

  private populateDraft(voucher: JournalVoucher): void {
    if (voucher.status !== JournalVoucherStatus.Draft || voucher.reversalOfVoucherId) {
      this.formAvailable.set(false);
      this.errorMessage.set('Only editable draft vouchers can be changed.');
      return;
    }

    this.draft = {
      branchId: voucher.branchId ?? this.branchOptions.assignedBranchId(),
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
  }

  private loadAccounts(): void {
    this.chartApi.list().subscribe({
      next: (accounts) => this.accounts.set(accounts),
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  private createEmptyDraft() {
    return {
      branchId: this.branchOptions.assignedBranchId(),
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
    return 'Journal voucher could not be loaded or saved.';
  }
}
