import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { SelectFieldComponent, SelectFieldOption } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { Branch, BranchesApiService } from './branches-api.service';
import { BranchBusinessDaysApiService } from './branch-business-days-api.service';

@Component({
  selector: 'app-branch-business-day-open-page',
  imports: [FormsModule, RouterLink, SelectFieldComponent, TextFieldComponent],
  templateUrl: './branch-business-day-open-page.component.html',
})
export class BranchBusinessDayOpenPageComponent {
  private readonly auth = inject(AuthService);
  private readonly branchesApi = inject(BranchesApiService);
  private readonly api = inject(BranchBusinessDaysApiService);
  private readonly router = inject(Router);
  protected readonly canOpen = this.auth.hasActiveOrganizationPermission('branches.business-days.open');
  protected readonly canOverrideBranch = this.auth.hasActiveOrganizationPermission('branches.manage');
  protected readonly assignedBranchId = computed(() => this.auth.activeOrganizationBranchId());
  protected readonly branches = signal<Branch[]>([]);
  protected readonly loadingBranches = signal(true);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly activeBranchOptions = computed<SelectFieldOption[]>(() =>
    this.branches()
      .filter((branch) => branch.isActive)
      .map((branch) => ({ value: branch.id, label: `${branch.code} — ${branch.name}` })),
  );
  protected readonly assignedBranchName = computed(() => {
    const branchId = this.assignedBranchId();
    return this.branches().find((branch) => branch.id === branchId)?.name ?? 'Assigned branch';
  });
  protected selectedBranchId = this.auth.activeOrganizationBranchId() ?? '';
  protected businessDate = this.localDate();

  constructor() {
    if (!this.canOpen) {
      this.loadingBranches.set(false);
      return;
    }

    this.branchesApi.list().pipe(finalize(() => this.loadingBranches.set(false))).subscribe({
      next: (branches) => this.branches.set(branches),
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected open(form: NgForm): void {
    const branchId = this.selectedBranchId || this.assignedBranchId();
    if (form.invalid || !branchId || this.saving()) {
      form.control.markAllAsTouched();
      if (!branchId) {
        this.errorMessage.set('Assign a branch to this staff member or choose one before opening its business day.');
      }
      return;
    }

    this.saving.set(true);
    this.errorMessage.set(null);
    this.api.open(branchId, this.businessDate)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => this.router.navigate(['/branches/business-days'], {
          state: { successMessage: 'Branch business day opened.' },
        }),
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
  }

  private localDate(): string {
    const now = new Date();
    return `${now.getFullYear()}-${String(now.getMonth() + 1).padStart(2, '0')}-${String(now.getDate()).padStart(2, '0')}`;
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse && typeof error.error === 'string') {
      return error.error;
    }
    return 'Branch business day could not be opened.';
  }
}
