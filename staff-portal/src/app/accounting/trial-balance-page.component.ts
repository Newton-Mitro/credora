import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { ChartAccountType } from './chart-of-accounts-api.service';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { TrialBalanceApiService, TrialBalanceRow } from './trial-balance-api.service';

@Component({
  selector: 'app-trial-balance-page',
  imports: [FormsModule, TextFieldComponent],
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

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse && typeof error.error === 'string') {
      return error.error;
    }
    return 'The trial balance could not be loaded.';
  }
}
