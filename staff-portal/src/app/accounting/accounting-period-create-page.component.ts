import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { AccountingPeriodsApiService, CreateAccountingPeriodPayload } from './accounting-periods-api.service';

@Component({
  selector: 'app-accounting-period-create-page',
  imports: [FormsModule, RouterLink, TextFieldComponent],
  templateUrl: './accounting-period-create-page.component.html',
})
export class AccountingPeriodCreatePageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(AccountingPeriodsApiService);
  private readonly router = inject(Router);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly canManage = signal(
    this.auth.hasActiveOrganizationPermission('accounting.periods.manage'),
  );
  protected draft = { code: '', name: '', startDate: '', endDate: '' };

  protected create(form: NgForm): void {
    if (form.invalid || this.saving()) {
      form.control.markAllAsTouched();
      return;
    }

    const payload: CreateAccountingPeriodPayload = {
      code: this.draft.code.trim().toUpperCase(),
      name: this.draft.name.trim(),
      startDate: this.draft.startDate,
      endDate: this.draft.endDate,
    };
    this.saving.set(true);
    this.errorMessage.set(null);
    this.api.create(payload).pipe(finalize(() => this.saving.set(false))).subscribe({
      next: () => this.router.navigate(['/accounting/periods'], {
        state: { successMessage: 'Accounting period created.' },
      }),
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse && typeof error.error === 'string') {
      return error.error;
    }
    return 'Accounting period could not be created.';
  }
}
