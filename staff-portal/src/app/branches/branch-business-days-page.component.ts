import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { PaginationComponent } from '../shared/pagination.component';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { UserFeedbackService } from '../shared/user-feedback.service';
import { Branch, BranchesApiService } from './branches-api.service';
import { BranchBusinessDay, BranchBusinessDaysApiService } from './branch-business-days-api.service';

@Component({
  selector: 'app-branch-business-days-page',
  imports: [DatePipe, FormsModule, PaginationComponent, RouterLink, SelectFieldComponent],
  templateUrl: './branch-business-days-page.component.html',
})
export class BranchBusinessDaysPageComponent {
  protected readonly auth = inject(AuthService);
  private readonly branchesApi = inject(BranchesApiService);
  private readonly api = inject(BranchBusinessDaysApiService);
  private readonly feedback = inject(UserFeedbackService);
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
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly canOpen = this.auth.hasActiveOrganizationPermission('branches.business-days.open');
  protected readonly canClose = this.auth.hasActiveOrganizationPermission('branches.business-days.close');
  protected readonly canManageBranches = this.auth.hasActiveOrganizationPermission('branches.manage');
  protected selectedBranchId = this.auth.activeOrganizationBranchId() ?? '';

  constructor() {
    const successMessage = window.history.state?.successMessage;
    if (typeof successMessage === 'string') this.feedback.success(successMessage);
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
    this.api.listPage(
      this.page(),
      this.pageSize,
      this.selectedBranchId,
      this.canManageBranches && !this.selectedBranchId,
    )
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

  protected async close(businessDay: BranchBusinessDay): Promise<void> {
    if (businessDay.isClosed || this.closingId()) return;
    this.closingId.set(businessDay.id);
    let acknowledgement: string | null;
    try {
      acknowledgement = await this.feedback.requestText(
        'Close business day?',
        `Close ${businessDay.branchName} for ${businessDay.businessDate}? ${
          businessDay.cashVarianceCount > 0
            ? `Acknowledge ${businessDay.cashVarianceCount} teller variance(s) to continue.`
            : ''
        }`,
        'Variance acknowledgement',
        businessDay.cashVarianceCount > 0
          ? 'Enter the reason for acknowledging the teller variance(s)'
          : 'Optional note',
        'Close business day',
        businessDay.cashVarianceCount > 0,
      );
    } catch (error) {
      this.closingId.set(null);
      this.errorMessage.set('The close confirmation could not be opened. Please try again.');
      throw error;
    }
    if (acknowledgement === null) {
      this.closingId.set(null);
      return;
    }

    this.errorMessage.set(null);
    this.api.close(businessDay.id, acknowledgement)
      .pipe(finalize(() => this.closingId.set(null)))
      .subscribe({
        next: () => {
          this.feedback.success('Branch business day closed.');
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
