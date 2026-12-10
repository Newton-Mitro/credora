import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import {
  BalanceSheet,
  FinancialStatements,
  FinancialStatementsApiService,
  IncomeStatement,
} from './financial-statements-api.service';

@Component({
  selector: 'app-financial-statements-page',
  imports: [FormsModule],
  templateUrl: './financial-statements-page.component.html',
})
export class FinancialStatementsPageComponent {
  private readonly api = inject(FinancialStatementsApiService);
  protected readonly incomeStatement = signal<IncomeStatement | null>(null);
  protected readonly balanceSheet = signal<BalanceSheet | null>(null);
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal<string | null>(null);
  protected filters = { fromDate: '', toDate: '' };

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

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse && typeof error.error === 'string') {
      return error.error;
    }
    return 'The financial statements could not be loaded.';
  }
}
