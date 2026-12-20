import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { CheckboxFieldComponent } from '../shared/forms/checkbox-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { BranchesApiService, UpdateBranchPayload } from './branches-api.service';

@Component({
  selector: 'app-branch-edit-page',
  imports: [FormsModule, RouterLink, CheckboxFieldComponent, TextFieldComponent],
  templateUrl: './branch-edit-page.component.html',
})
export class BranchEditPageComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(BranchesApiService);
  private readonly auth = inject(AuthService);
  private readonly branchId = this.route.snapshot.paramMap.get('id');

  protected readonly canManage = signal(
    this.auth.hasActiveOrganizationPermission('branches.manage'),
  );
  protected readonly loading = signal(true);
  protected readonly loaded = signal(false);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected draft = { code: '', name: '', address: '', phone: '', isActive: true };

  constructor() {
    if (!this.canManage()) {
      this.loading.set(false);
      return;
    }

    if (!this.branchId) {
      this.errorMessage.set('A branch ID is required.');
      this.loading.set(false);
      return;
    }

    this.api.get(this.branchId).pipe(finalize(() => this.loading.set(false))).subscribe({
      next: (branch) => {
        this.draft = {
          code: branch.code,
          name: branch.name,
          address: branch.address ?? '',
          phone: branch.phone ?? '',
          isActive: branch.isActive,
        };
        this.loaded.set(true);
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected update(form: NgForm): void {
    if (form.invalid || this.saving() || !this.branchId) {
      form.control.markAllAsTouched();
      return;
    }

    const payload: UpdateBranchPayload = {
      code: this.draft.code.trim().toUpperCase(),
      name: this.draft.name.trim(),
      address: this.optional(this.draft.address),
      phone: this.optional(this.draft.phone),
      isActive: this.draft.isActive,
    };

    this.saving.set(true);
    this.errorMessage.set(null);
    this.api.update(this.branchId, payload).pipe(finalize(() => this.saving.set(false))).subscribe({
      next: () => void this.router.navigateByUrl('/branches/index'),
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  private optional(value: string): string | null {
    return value.trim() || null;
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (typeof error.error === 'string') return error.error;
      if (error.status === 404) return 'Branch was not found in this organization.';
    }
    return 'Branch could not be loaded or updated.';
  }
}
