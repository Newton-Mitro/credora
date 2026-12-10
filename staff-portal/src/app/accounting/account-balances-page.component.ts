import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { ChartAccountType, NormalBalance } from './chart-of-accounts-api.service';
import { AccountBalanceRow, AccountBalancesApiService } from './account-balances-api.service';

@Component({
  selector: 'app-account-balances-page',
  imports: [FormsModule],
  templateUrl: './account-balances-page.component.html',
})
export class AccountBalancesPageComponent {
  private readonly api = inject(AccountBalancesApiService);
  protected readonly rows = signal<AccountBalanceRow[]>([]);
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
        next: (result) => this.rows.set(result.rows),
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
  }

  protected accountTypeLabel(accountType: ChartAccountType): string {
    return ChartAccountType[accountType] ?? 'Unknown';
  }

  protected normalBalanceLabel(normalBalance: NormalBalance): string {
    return NormalBalance[normalBalance] ?? 'Unknown';
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse && typeof error.error === 'string') {
      return error.error;
    }
    return 'Account balances could not be loaded.';
  }
}
