import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { IdentifierDisplayComponent } from '../shared/identifier-display.component';
import { IdentifierTextComponent } from '../shared/identifier-text.component';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { PaginationComponent } from '../shared/pagination.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { GeneralLedgerApiService, GeneralLedgerEntry } from './general-ledger-api.service';

@Component({
  selector: 'app-general-ledger-page',
  imports: [FormsModule, IdentifierDisplayComponent, IdentifierTextComponent, PaginationComponent, TextFieldComponent],
  templateUrl: './general-ledger-page.component.html',
})
export class GeneralLedgerPageComponent {
  private readonly api = inject(GeneralLedgerApiService);
  protected readonly entries = signal<GeneralLedgerEntry[]>([]);
  protected readonly page = signal(1);
  protected readonly pageSize = DEFAULT_PAGE_SIZE;
  protected readonly totalCount = signal(0);
  protected readonly totalDebits = signal('0');
  protected readonly totalCredits = signal('0');
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal<string | null>(null);
  protected filters = { fromDate: '', toDate: '', search: '' };

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.errorMessage.set(null);
    this.api.listPage(this.page(), this.pageSize, this.filters)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result) => {
          this.entries.set(result.entries.items);
          this.totalCount.set(result.entries.totalCount);
          this.totalDebits.set(result.totalDebits);
          this.totalCredits.set(result.totalCredits);
        },
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
  }

  protected applyFilters(): void {
    if (this.filters.fromDate && this.filters.toDate && this.filters.fromDate > this.filters.toDate) {
      this.errorMessage.set('The start date must be on or before the end date.');
      return;
    }
    this.page.set(1);
    this.load();
  }

  protected changePage(page: number): void {
    this.page.set(page);
    this.load();
  }

  protected formatAmount(amount: string, currencyCode: string): string {
    return `${amount} ${currencyCode}`;
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse && typeof error.error === 'string') {
      return error.error;
    }
    return 'The general ledger could not be loaded.';
  }
}
