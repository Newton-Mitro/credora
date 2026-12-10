import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { AbstractControl, FormControl, FormGroup, ReactiveFormsModule, ValidationErrors, ValidatorFn, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AppIconComponent } from '../shared/app-icon.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { ThemeService } from '../theme/theme.service';
import { InvitationsApiService } from './invitations-api.service';

const passwordsMatch: ValidatorFn = (control: AbstractControl): ValidationErrors | null =>
  control.get('password')?.value === control.get('confirmPassword')?.value
    ? null
    : { passwordsDoNotMatch: true };

@Component({
  selector: 'app-accept-invitation-page',
  imports: [ReactiveFormsModule, RouterLink, AppIconComponent, TextFieldComponent],
  templateUrl: './accept-invitation-page.component.html',
})
export class AcceptInvitationPageComponent {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly api = inject(InvitationsApiService);
  protected readonly theme = inject(ThemeService);
  protected readonly invitationId = signal('');
  protected readonly token = signal('');
  protected readonly submitting = signal(false);
  protected readonly accepted = signal(false);
  protected readonly passwordVisible = signal(false);
  protected readonly confirmPasswordVisible = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly form = new FormGroup({
    password: new FormControl('', {
      nonNullable: true,
      validators: [
        Validators.required,
        Validators.minLength(12),
        Validators.maxLength(128),
        Validators.pattern(/^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{12,128}$/),
      ],
    }),
    confirmPassword: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
  }, { validators: passwordsMatch });

  constructor() {
    this.route.queryParamMap.subscribe((params) => {
      this.invitationId.set(params.get('invitationId') ?? '');
    });
    this.route.fragment.subscribe((fragment) => {
      this.token.set(fragment ? new URLSearchParams(fragment).get('token') ?? '' : '');
    });
  }

  protected accept(): void {
    if (this.form.invalid || !this.invitationId() || !this.token() || this.submitting()) {
      this.form.markAllAsTouched();
      if (!this.invitationId() || !this.token()) {
        this.errorMessage.set('This invitation link is missing required information.');
      }
      return;
    }

    this.errorMessage.set(null);
    this.submitting.set(true);
    this.api.acceptInvitation(
      this.invitationId(),
      this.token(),
      this.form.controls.password.value,
    ).pipe(
      finalize(() => this.submitting.set(false)),
    ).subscribe({
      next: () => {
        this.accepted.set(true);
        void this.router.navigate([], {
          queryParams: { invitationId: null },
          fragment: '',
          replaceUrl: true,
        });
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected togglePasswordVisibility(field: 'password' | 'confirmPassword'): void {
    if (field === 'password') this.passwordVisible.update((visible) => !visible);
    else this.confirmPasswordVisible.update((visible) => !visible);
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 400) {
        return 'The invitation may be expired or invalid, or the password does not meet the account requirements.';
      }
      if (error.status === 409) return 'An account already exists for this invitation. Contact your organization administrator.';
      if (error.status === 0) return 'The service could not be reached. Check the connection and try again.';
      return `The request failed (HTTP ${error.status}). Try again or contact your organization administrator.`;
    }
    return 'The invitation could not be accepted. Try again.';
  }
}
