import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { IdentifierDisplayComponent } from '../shared/identifier-display.component';
import { IdentifierTextComponent } from '../shared/identifier-text.component';
import { PaginationComponent } from '../shared/pagination.component';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { TextareaFieldComponent } from '../shared/forms/textarea-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { UserFeedbackService } from '../shared/user-feedback.service';
import {
  JournalVoucher,
  JournalVoucherStatus,
  JournalVouchersApiService,
} from './journal-vouchers-api.service';

@Component({
  selector: 'app-journal-vouchers-page',
  imports: [FormsModule, IdentifierDisplayComponent, IdentifierTextComponent, PaginationComponent, RouterLink, TextareaFieldComponent, TextFieldComponent],
  templateUrl: './journal-vouchers-page.component.html',
})
export class JournalVouchersPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(JournalVouchersApiService);
  private readonly feedback = inject(UserFeedbackService);
  protected readonly vouchers = signal<JournalVoucher[]>([]);
  protected readonly page = signal(1);
  protected readonly pageSize = DEFAULT_PAGE_SIZE;
  protected readonly totalCount = signal(0);
  protected readonly loading = signal(true);
  protected readonly postingId = signal<string | null>(null);
  protected readonly reversalSource = signal<JournalVoucher | null>(null);
  protected readonly reversalSaving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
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
  protected postingDate = this.localDate();
  protected reversalTransactionDate = this.localDate();
  protected reversalReason = '';
  private readonly postingRequestKeys = new Map<string, string>();

  constructor() {
    this.load();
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

  protected async discard(voucher: JournalVoucher): Promise<void> {
    if (!await this.feedback.confirm(
      'Discard draft voucher?',
      `Discard "${voucher.description}"? This cannot be undone.`,
      'Discard voucher',
    )) return;
    this.errorMessage.set(null);
    this.api.discard(voucher.id).subscribe({
      next: () => {
        this.feedback.success('Draft voucher discarded.');
        if (this.vouchers().length === 1 && this.page() > 1) this.page.update((value) => value - 1);
        this.load();
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected async post(voucher: JournalVoucher): Promise<void> {
    if (voucher.status !== JournalVoucherStatus.Draft || !this.postingDate || this.postingId()) return;
    if (!await this.feedback.confirm(
      'Post journal voucher?',
      `Post "${voucher.description}" to the ledger on ${this.postingDate}? Posted entries cannot be edited.`,
      'Post voucher',
    )) return;

    const idempotencyKey = this.postingRequestKeys.get(voucher.id) ?? window.crypto.randomUUID();
    this.postingRequestKeys.set(voucher.id, idempotencyKey);
    this.postingId.set(voucher.id);
    this.errorMessage.set(null);
    this.api.post(voucher.id, {
      postingDate: this.postingDate,
      idempotencyKey,
      branchId: voucher.branchId,
    }).pipe(finalize(() => this.postingId.set(null))).subscribe({
      next: () => {
        this.postingRequestKeys.delete(voucher.id);
        this.feedback.success('Voucher posted to the ledger.');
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
  }

  protected createReversal(form: NgForm): void {
    const source = this.reversalSource();
    if (!source || form.invalid || this.reversalSaving()) {
      form.control.markAllAsTouched();
      return;
    }
    this.reversalSaving.set(true);
    this.errorMessage.set(null);
    this.api.createReversal(source.id, {
      transactionDate: this.reversalTransactionDate,
      reason: this.reversalReason.trim(),
    }).pipe(finalize(() => this.reversalSaving.set(false))).subscribe({
      next: () => {
        this.reversalSource.set(null);
        this.reversalReason = '';
        this.feedback.success('Reversal draft created. A different staff member must post it.');
        this.load();
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected cancelReversal(): void {
    this.reversalSource.set(null);
    this.reversalReason = '';
  }

  protected statusLabel(status: JournalVoucher['status']): string {
    return status === JournalVoucherStatus.Posted ? 'Posted' : 'Draft';
  }

  protected formatAmount(amount: string, currencyCode: string): string {
    return `${amount} ${currencyCode}`;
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
