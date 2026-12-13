import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, ValidatorFn, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { AppIconComponent } from '../shared/app-icon.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { AuthService } from './auth.service';

const passwordGroupValidator: ValidatorFn = (control) => {
  const currentPassword = control.get('currentPassword')?.value;
  const newPassword = control.get('newPassword')?.value;
  const confirmPassword = control.get('confirmPassword')?.value;
  if (!newPassword || !confirmPassword) return null;
  if (newPassword !== confirmPassword) return { passwordsDoNotMatch: true };
  return newPassword === currentPassword ? { passwordUnchanged: true } : null;
};

@Component({
  selector: 'app-account-profile-page',
  imports: [ReactiveFormsModule, AppIconComponent, TextFieldComponent],
  templateUrl: './account-profile-page.component.html',
})
export class AccountProfilePageComponent {
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthService);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly accountType = computed(() =>
    this.auth.currentUser()?.isPlatformAdministrator ? 'Platform administrator' : 'Organization staff',
  );
  protected readonly passwordForm = new FormGroup({
    currentPassword: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(256)],
    }),
    newPassword: new FormControl('', {
      nonNullable: true,
      validators: [
        Validators.required,
        Validators.minLength(12),
        Validators.maxLength(128),
        Validators.pattern(/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^a-zA-Z0-9]).+$/),
      ],
    }),
    confirmPassword: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(128)],
    }),
  }, { validators: passwordGroupValidator });

  protected changePassword(): void {
    if (this.saving()) return;
    if (this.passwordForm.invalid) {
      this.passwordForm.markAllAsTouched();
      return;
    }

    this.errorMessage.set(null);
    this.saving.set(true);
    const { currentPassword, newPassword } = this.passwordForm.getRawValue();
    this.auth.changePassword(currentPassword, newPassword)
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => {
          this.auth.clearSession();
          void this.router.navigate(['/login'], { queryParams: { passwordChanged: 'true' } });
        },
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
  }

  private describeError(error: unknown): string {
    if (!(error instanceof HttpErrorResponse)) {
      return 'The password could not be changed. Please try again.';
    }
    if (error.status === 400) {
      if (typeof error.error === 'string') return error.error;
      if (Array.isArray(error.error)) {
        const messages = error.error.filter((message): message is string => typeof message === 'string');
        if (messages.length > 0) return messages.join(' ');
      }
      return 'The new password does not meet the account requirements.';
    }
    if (error.status === 423) return 'This account is temporarily locked. Try again later.';
    if (error.status === 401) return 'Your session has expired. Sign in again before changing your password.';
    return 'The password could not be changed. Please try again.';
  }
}
