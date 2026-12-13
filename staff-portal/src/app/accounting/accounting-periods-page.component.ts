import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { PaginationComponent } from '../shared/pagination.component';
import {
  AccountingPeriod,
  AccountingPeriodsApiService,
} from './accounting-periods-api.service';

@Component({
  selector: 'app-accounting-periods-page',
  imports: [PaginationComponent, RouterLink],
  templateUrl: './accounting-periods-page.component.html',
})
export class AccountingPeriodsPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(AccountingPeriodsApiService);
  protected readonly periods = signal<AccountingPeriod[]>([]);
  protected readonly page = signal(1);
  protected readonly pageSize = DEFAULT_PAGE_SIZE;
  protected readonly totalCount = signal(0);
  protected readonly loading = signal(true);
  protected readonly closingId = signal<string | null>(null);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);
  protected readonly canManage = signal(
    this.auth.hasActiveOrganizationPermission('accounting.periods.manage'),
  );
  protected readonly canClose = signal(
    this.auth.hasActiveOrganizationPermission('accounting.periods.close'),
  );
  constructor() {
    const successMessage = window.history.state?.successMessage;
    if (typeof successMessage === 'string') this.successMessage.set(successMessage);
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.errorMessage.set(null);
    this.api.listPage(this.page(), this.pageSize).pipe(finalize(() => this.loading.set(false))).subscribe({
      next: (result) => {
        this.periods.set(result.items);
        this.totalCount.set(result.totalCount);
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected changePage(page: number): void {
    this.page.set(page);
    this.load();
  }

  protected close(period: AccountingPeriod): void {
    if (!window.confirm(`Close accounting period "${period.name}"? This cannot be undone.`)) return;
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.closingId.set(period.id);
    this.api.close(period.id).pipe(finalize(() => this.closingId.set(null))).subscribe({
      next: () => {
        this.successMessage.set('Accounting period closed.');
        this.load();
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse && typeof error.error === 'string') {
      return error.error;
    }
    return 'Accounting periods could not be loaded or saved.';
  }
}
