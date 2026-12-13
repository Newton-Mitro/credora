import { Component, inject, signal } from '@angular/core';
import { HttpErrorResponse } from '@angular/common/http';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from './auth.service';
import { AppIconComponent } from '../shared/app-icon.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { ThemeService } from '../theme/theme.service';

@Component({
  selector: 'app-login-page',
  imports: [ReactiveFormsModule, RouterLink, AppIconComponent, TextFieldComponent],
  templateUrl: './login-page.component.html',
})
export class LoginPageComponent {
  private readonly auth = inject(AuthService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly theme = inject(ThemeService);
  protected readonly submitting = signal(false);
  protected readonly passwordVisible = signal(false);
  protected readonly requiresTwoFactor = signal(false);
  protected readonly usingRecoveryCode = signal(false);
  protected readonly usingEmailCode = signal(false);
  protected readonly emailOtpAvailable = signal(false);
  protected readonly sendingEmailCode = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly statusMessage = signal<string | null>(null);
  protected readonly form = new FormGroup({
    email: new FormControl('', { nonNullable: true, validators: [Validators.required, Validators.email] }),
    password: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    secondFactorCode: new FormControl('', { nonNullable: true }),
  });

  constructor() {
    if (this.route.snapshot.queryParamMap.get('passwordChanged') === 'true') {
      this.statusMessage.set('Your password has been changed. Sign in with your new password.');
    }
  }

  protected submit(): void {
    if (this.submitting()) return;

    const { email, password, secondFactorCode } = this.form.controls;
    if ((!this.requiresTwoFactor() && (email.invalid || password.invalid)) ||
        (this.requiresTwoFactor() && !secondFactorCode.value.trim())) {
      if (this.requiresTwoFactor()) secondFactorCode.markAsTouched();
      else {
        email.markAsTouched();
        password.markAsTouched();
      }
      return;
    }

    this.submitting.set(true);
    this.errorMessage.set(null);
    this.auth.login(
      email.value,
      password.value,
      this.requiresTwoFactor() && !this.usingRecoveryCode() && !this.usingEmailCode()
        ? secondFactorCode.value.trim()
        : undefined,
      this.requiresTwoFactor() && this.usingRecoveryCode() ? secondFactorCode.value.trim() : undefined,
      this.requiresTwoFactor() && this.usingEmailCode() ? secondFactorCode.value.trim() : undefined,
    ).pipe(finalize(() => this.submitting.set(false))).subscribe({
      next: (result) => {
        if (result.requiresTwoFactor) {
          this.requiresTwoFactor.set(true);
          this.emailOtpAvailable.set(result.emailOtpAvailable);
          secondFactorCode.reset();
          return;
        }
        void this.router.navigateByUrl('/');
      },
      error: (error: unknown) => {
        this.errorMessage.set(error instanceof HttpErrorResponse && error.status === 401
          ? this.requiresTwoFactor()
            ? this.usingRecoveryCode()
              ? 'That recovery code could not be verified. Try another unused code.'
              : this.usingEmailCode()
                ? 'That email code could not be verified. Check the latest code in your inbox.'
                : 'That authenticator code could not be verified. Check your device clock and try again.'
            : 'Those sign-in details could not be verified. Check your account details or contact your administrator.'
          : 'Sign-in is temporarily unavailable. Please try again shortly or contact your administrator.');
      },
    });
  }

  protected toggleRecoveryMode(): void {
    this.usingRecoveryCode.update((usingRecoveryCode) => !usingRecoveryCode);
    this.usingEmailCode.set(false);
    this.form.controls.secondFactorCode.reset();
    this.errorMessage.set(null);
    this.statusMessage.set(null);
  }

  protected useEmailCode(): void {
    this.usingEmailCode.set(true);
    this.usingRecoveryCode.set(false);
    this.form.controls.secondFactorCode.reset();
    this.errorMessage.set(null);
  }

  protected useAuthenticatorCode(): void {
    this.usingEmailCode.set(false);
    this.usingRecoveryCode.set(false);
    this.form.controls.secondFactorCode.reset();
    this.errorMessage.set(null);
    this.statusMessage.set(null);
  }

  protected requestEmailOtp(): void {
    if (this.sendingEmailCode() || !this.emailOtpAvailable()) return;

    this.sendingEmailCode.set(true);
    this.errorMessage.set(null);
    this.statusMessage.set(null);
    this.auth.requestEmailOtp(
      this.form.controls.email.value,
      this.form.controls.password.value,
    ).pipe(finalize(() => this.sendingEmailCode.set(false))).subscribe({
      next: () => {
        this.useEmailCode();
        this.statusMessage.set('A sign-in code was sent to your verified account email. It expires in 10 minutes.');
      },
      error: (error: unknown) => {
        this.errorMessage.set(error instanceof HttpErrorResponse && error.status === 429
          ? 'Please wait before requesting another email code.'
          : error instanceof HttpErrorResponse && error.status === 503
            ? 'Email delivery is temporarily unavailable. Use your authenticator or a recovery code.'
            : 'The email code could not be sent. Check your sign-in details or try again later.');
      },
    });
  }

  protected backToCredentials(): void {
    this.requiresTwoFactor.set(false);
    this.usingRecoveryCode.set(false);
    this.usingEmailCode.set(false);
    this.emailOtpAvailable.set(false);
    this.form.controls.secondFactorCode.reset();
    this.errorMessage.set(null);
    this.statusMessage.set(null);
  }

  protected togglePasswordVisibility(): void {
    this.passwordVisible.update((visible) => !visible);
  }
}
