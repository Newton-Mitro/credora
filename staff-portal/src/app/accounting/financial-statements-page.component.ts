import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { AppIconComponent } from '../shared/app-icon.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { ReportPdfExportButtonComponent } from '../shared/report-pdf-export-button.component';
import { ReportPdfSection } from '../shared/report-pdf.service';
import {
  BalanceSheet,
  FinancialStatements,
  FinancialStatementsApiService,
  IncomeStatement,
} from './financial-statements-api.service';

@Component({
  selector: 'app-financial-statements-page',
  imports: [
    FormsModule,
    AppIconComponent,
    TextFieldComponent,
    ReportPdfExportButtonComponent,
  ],
  templateUrl: './financial-statements-page.component.html',
})
export class FinancialStatementsPageComponent {
  private readonly api = inject(FinancialStatementsApiService);
  protected readonly incomeStatement = signal<IncomeStatement | null>(null);
  protected readonly balanceSheet = signal<BalanceSheet | null>(null);
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal<string | null>(null);
  protected filters = { fromDate: '', toDate: '' };
  protected readonly summaryBars = computed(() => {
    const income = this.incomeStatement();
    if (!income) return [];
    return [
      { label: 'Income', amount: income.totalIncome, icon: 'coins' as const, tone: 'primary' as const },
      { label: 'Expenses', amount: income.totalExpenses, icon: 'wallet' as const, tone: 'secondary' as const },
      { label: 'Net income', amount: income.netIncome, icon: 'chartLine' as const, tone: 'success' as const },
    ].map((bar) => ({ ...bar, width: this.barWidth(bar.amount) }));
  });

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
    this.api.get(this.filters.fromDate, this.filters.toDate)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result: FinancialStatements) => {
          this.incomeStatement.set(result.incomeStatement);
          this.balanceSheet.set(result.balanceSheet);
        },
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
  }

  protected reportContext(): string {
    const fromDate = this.filters.fromDate || 'Beginning';
    const toDate = this.filters.toDate || 'Today';
    return `Income statement period: ${fromDate} to ${toDate} · Balance sheet through: ${toDate}`;
  }

  protected pdfSections(): ReportPdfSection[] {
    const income = this.incomeStatement();
    const balance = this.balanceSheet();
    if (!income || !balance) return [];

    return [
      {
        title: 'Income statement',
        columns: ['Category', 'Account code', 'Account', 'Amount'],
        rows: [
          ...income.income.map((line) => ['Income', line.accountCode, line.accountName, line.amount]),
          ['Total income', '', '', income.totalIncome],
          ...income.expenses.map((line) => ['Expense', line.accountCode, line.accountName, line.amount]),
          ['Total expenses', '', '', income.totalExpenses],
          ['Net income', '', '', income.netIncome],
        ],
        rightAlignedColumns: [3],
      },
      {
        title: 'Balance sheet',
        columns: ['Category', 'Account code', 'Account', 'Amount'],
        rows: [
          ...balance.assets.map((line) => ['Asset', line.accountCode, line.accountName, line.amount]),
          ['Total assets', '', '', balance.totalAssets],
          ...balance.liabilities.map((line) => ['Liability', line.accountCode, line.accountName, line.amount]),
          ['Total liabilities', '', '', balance.totalLiabilities],
          ...balance.equity.map((line) => ['Equity', line.accountCode, line.accountName, line.amount]),
          ['Current period net income', '', '', balance.currentPeriodNetIncome],
          ['Total equity', '', '', balance.totalEquity],
          ['Balance status', '', balance.isBalanced ? 'Balanced' : 'Out of balance', ''],
        ],
        rightAlignedColumns: [3],
      },
    ];
  }

  protected barWidth(amount: string): number {
    const income = this.incomeStatement();
    if (!income) return 0;
    const values = [income.totalIncome, income.totalExpenses, income.netIncome].map(Number);
    const value = Number(amount);
    const maximum = Math.max(...values.map(Math.abs), 0);
    return Number.isFinite(value) && maximum > 0 ? (Math.abs(value) / maximum) * 100 : 0;
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse && typeof error.error === 'string') {
      return error.error;
    }
    return 'The financial statements could not be loaded.';
  }
}
