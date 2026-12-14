import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { BranchOptionsService } from '../shared/branch-options.service';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { HrApiService } from './hr-api.service';

@Component({
  selector: 'app-employee-create-page',
  imports: [FormsModule, RouterLink, SelectFieldComponent, TextFieldComponent],
  templateUrl: './employee-create-page.component.html',
})
export class EmployeeCreatePageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(HrApiService);
  private readonly router = inject(Router);
  protected readonly branchOptions = inject(BranchOptionsService);
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly canManage = signal(
    this.auth.hasActiveOrganizationPermission('hr.manage'),
  );
  protected draft = {
    employeeNumber: '',
    displayName: '',
    email: '',
    phone: '',
    joinedOn: '',
    branchId: this.branchOptions.assignedBranchId(),
  };

  constructor() {
    this.branchOptions.load();
  }

  protected create(form: NgForm): void {
    if (form.invalid || !this.canManage() || this.saving()) {
      form.control.markAllAsTouched();
      return;
    }

    this.error.set(null);
    this.saving.set(true);
    this.api.createEmployee({
      employeeNumber: this.draft.employeeNumber,
      displayName: this.draft.displayName,
      userId: null,
      email: this.draft.email || null,
      phone: this.draft.phone || null,
      joinedOn: this.draft.joinedOn || null,
      branchId: this.draft.branchId,
    }).pipe(finalize(() => this.saving.set(false))).subscribe({
      next: () => this.router.navigate(['/hr/employees'], {
        state: { successMessage: 'Employee created.' },
      }),
      error: (error: unknown) => this.error.set(this.describeError(error)),
    });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (typeof error.error === 'string') return error.error;
      if (
        typeof error.error === 'object' &&
        error.error !== null &&
        'detail' in error.error &&
        typeof error.error.detail === 'string'
      ) {
        return error.error.detail;
      }
    }
    return 'Employee could not be created.';
  }
}
