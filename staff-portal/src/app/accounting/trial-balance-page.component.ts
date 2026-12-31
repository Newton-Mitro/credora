import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { ChartAccountType } from './chart-of-accounts-api.service';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { ReportPdfExportButtonComponent } from '../shared/report-pdf-export-button.component';
import { ReportPdfSection } from '../shared/report-pdf.service';
import { TrialBalanceApiService, TrialBalanceRow } from './trial-balance-api.service';

@Component({
  selector: 'app-trial-balance-page',
  imports: [
    FormsModule,
    TextFieldComponent,
    ReportPdfExportButtonComponent,
  ],
  templateUrl: './trial-balance-page.component.html',
})
export class TrialBalancePageComponent {
  private readonly api = inject(TrialBalanceApiService);
  protected readonly rows = signal<TrialBalanceRow[]>([]);
  protected readonly totalDebits = signal('0');
  protected readonly totalCredits = signal('0');
  protected readonly isBalanced = signal(true);
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal<string | null>(null);
  protected filters = { fromDate: '', toDate: '', search: '' };

  constructor() {
    this.load();
  }

  protected load(): void {
    if (this.filters.fromDate && this.filters.toDate && this.filters.fromDate > this.filters.toDate) {
      this.errorMessage.set('The start date must be on or before the end date.');
      this.loading.set(false);
      return;
    }
    this.loading.set(true);
    this.errorMessage.set(null);
    this.api.get(this.filters.fromDate, this.filters.toDate, this.filters.search)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result) => {
          this.rows.set(result.rows);
          this.totalDebits.set(result.totalDebits);
          this.totalCredits.set(result.totalCredits);
          this.isBalanced.set(result.isBalanced);
        },
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
  }

  protected accountTypeLabel(accountType: ChartAccountType): string {
    return ChartAccountType[accountType] ?? 'Unknown';
  }

  protected reportContext(): string {
    const fromDate = this.filters.fromDate || 'Beginning';
    const toDate = this.filters.toDate || 'Today';
    const search = this.filters.search.trim();
    return `Posting date: ${fromDate} to ${toDate}${search ? ` · Account filter: ${search}` : ''}`;
  }

  protected pdfSections(): ReportPdfSection[] {
    return [
      {
        title: 'Account balances',
        columns: ['Account code', 'Account name', 'Account type', 'Debit balance', 'Credit balance'],
        rows: this.rows().map((row) => [
          row.accountCode,
          row.accountName,
          this.accountTypeLabel(row.accountType),
          row.debitBalance,
          row.creditBalance,
        ]),
        rightAlignedColumns: [3, 4],
      },
      {
        title: 'Trial balance totals',
        columns: ['Total debits', 'Total credits', 'Status'],
        rows: [[this.totalDebits(), this.totalCredits(), this.isBalanced() ? 'Balanced' : 'Out of balance']],
        rightAlignedColumns: [0, 1],
      },
    ];
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse && typeof error.error === 'string') {
      return error.error;
    }
    return 'The trial balance could not be loaded.';
  }
}
