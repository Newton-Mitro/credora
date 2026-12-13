import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { PaginationComponent } from '../shared/pagination.component';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { Branch, BranchesApiService } from './branches-api.service';
import { BranchBusinessDay, BranchBusinessDaysApiService } from './branch-business-days-api.service';

@Component({
  selector: 'app-branch-business-days-page',
  imports: [DatePipe, FormsModule, PaginationComponent, RouterLink, SelectFieldComponent, TextFieldComponent],
  templateUrl: './branch-business-days-page.component.html',
})
export class BranchBusinessDaysPageComponent {
  private readonly auth = inject(AuthService);
  private readonly branchesApi = inject(BranchesApiService);
  private readonly api = inject(BranchBusinessDaysApiService);
  protected readonly branches = signal<Branch[]>([]);
  protected readonly branchFilterOptions = computed(() => [
    { value: '', label: 'All branches' },
    ...this.branches().map((branch) => ({
      value: branch.id,
      label: `${branch.code} — ${branch.name}`,
    })),
  ]);
  protected readonly businessDays = signal<BranchBusinessDay[]>([]);
  protected readonly page = signal(1);
  protected readonly pageSize = DEFAULT_PAGE_SIZE;
  protected readonly totalCount = signal(0);
  protected readonly loading = signal(true);
  protected readonly closingId = signal<string | null>(null);
  protected readonly closeFormDayId = signal<string | null>(null);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);
  protected readonly canOpen = this.auth.hasActiveOrganizationPermission('branches.business-days.open');
  protected readonly canClose = this.auth.hasActiveOrganizationPermission('branches.business-days.close');
  protected selectedBranchId = '';
  protected cashVarianceAcknowledgementReason = '';

  constructor() {
    const successMessage = window.history.state?.successMessage;
    if (typeof successMessage === 'string') this.successMessage.set(successMessage);
    this.loadBranches();
  }

  protected loadBranches(): void {
    this.branchesApi.list().subscribe({
      next: (branches) => {
        this.branches.set(branches);
        this.load();
      },
      error: (error: unknown) => {
        this.loading.set(false);
        this.errorMessage.set(this.describeError(error));
      },
    });
  }

  protected load(): void {
    this.loading.set(true);
    this.errorMessage.set(null);
    this.api.listPage(this.page(), this.pageSize, this.selectedBranchId)
      .pipe(finalize(() => this.loading.set(false)))
      .subscribe({
        next: (result) => {
          this.businessDays.set(result.items);
          this.totalCount.set(result.totalCount);
        },
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
  }

  protected changeBranch(): void {
    this.page.set(1);
    this.load();
  }

  protected changePage(page: number): void {
    this.page.set(page);
    this.load();
  }

  protected beginClose(businessDay: BranchBusinessDay): void {
    if (businessDay.isClosed || this.closingId()) return;
    this.closeFormDayId.set(businessDay.id);
    this.cashVarianceAcknowledgementReason = '';
  }

  protected close(businessDay: BranchBusinessDay, form: NgForm): void {
    if (businessDay.isClosed || this.closingId()) return;
    if (form.invalid) {
      form.control.markAllAsTouched();
      return;
    }
    if (!window.confirm(`Close ${businessDay.branchName} for ${businessDay.businessDate}?`)) return;

    this.closingId.set(businessDay.id);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.api.close(businessDay.id, this.cashVarianceAcknowledgementReason.trim())
      .pipe(finalize(() => this.closingId.set(null)))
      .subscribe({
        next: () => {
          this.successMessage.set('Branch business day closed.');
          this.closeFormDayId.set(null);
          this.load();
        },
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
  }

  protected statusLabel(businessDay: BranchBusinessDay): string {
    return businessDay.isClosed ? 'Closed' : 'Open';
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse && typeof error.error === 'string') {
      return error.error;
    }
    return 'Branch business-day data could not be loaded or saved.';
  }
}
