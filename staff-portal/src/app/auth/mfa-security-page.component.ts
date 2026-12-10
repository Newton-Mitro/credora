import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormControl, FormGroup, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { toDataURL } from 'qrcode';
import { AuthService } from './auth.service';
import { MfaApiService, MfaSetup } from './mfa-api.service';
import { AppIconComponent } from '../shared/app-icon.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';

@Component({
  selector: 'app-mfa-security-page',
  imports: [ReactiveFormsModule, AppIconComponent, TextFieldComponent],
  templateUrl: './mfa-security-page.component.html',
})
export class MfaSecurityPageComponent {
  private readonly api = inject(MfaApiService);
  private readonly auth = inject(AuthService);
  private readonly router = inject(Router);
  protected readonly loading = signal(true);
  protected readonly statusLoaded = signal(false);
  protected readonly saving = signal(false);
  protected readonly isEnabled = signal(false);
  protected readonly emailOtpEnabled = signal(false);
  protected readonly canEnableEmailOtp = signal(false);
  protected readonly setup = signal<MfaSetup | null>(null);
  protected readonly qrCodeDataUrl = signal<string | null>(null);
  protected readonly qrCodeError = signal(false);
  protected readonly recoveryCodes = signal<string[] | null>(null);
  protected readonly usingRecoveryCode = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);
  protected readonly setupForm = new FormGroup({
    code: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.pattern(/^\d{6}$/)],
    }),
  });
  protected readonly startForm = new FormGroup({
    password: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
  });
  protected readonly securityForm = new FormGroup({
    password: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
    code: new FormControl('', { nonNullable: true, validators: [Validators.required] }),
  });

  constructor() {
    this.loadStatus();
  }

  protected beginSetup(): void {
    if (this.startForm.invalid || this.saving()) {
      this.startForm.markAllAsTouched();
      return;
    }
    this.clearMessages();
    this.saving.set(true);
    this.api.setup(this.startForm.controls.password.value).pipe(finalize(() => this.saving.set(false))).subscribe({
      next: (setup) => {
        this.setup.set(setup);
        this.generateQrCode(setup.otpAuthUri);
        this.startForm.reset();
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected enable(): void {
    if (this.setupForm.invalid || this.saving()) {
      this.setupForm.markAllAsTouched();
      return;
    }
    this.clearMessages();
    this.saving.set(true);
    this.api.enable(this.setupForm.controls.code.value.trim()).pipe(
      finalize(() => this.saving.set(false)),
    ).subscribe({
      next: (response) => {
        this.isEnabled.set(true);
        this.setup.set(null);
        this.setupForm.reset();
        this.recoveryCodes.set(response.recoveryCodes);
        this.successMessage.set('Authenticator MFA is now enabled.');
      },
      error: (error: unknown) => this.errorMessage.set(
        error instanceof HttpErrorResponse && error.status === 401
          ? 'Your session is no longer valid. Sign in again, then return to Security to finish setup.'
          : this.describeError(error),
      ),
    });
  }

  protected cancelSetup(): void {
    this.setup.set(null);
    this.qrCodeDataUrl.set(null);
    this.qrCodeError.set(false);
    this.setupForm.reset();
    this.startForm.reset();
    this.clearMessages();
  }

  protected toggleRecoveryMode(): void {
    this.usingRecoveryCode.update((using) => !using);
    this.securityForm.controls.code.reset();
    this.clearMessages();
  }

  protected regenerateRecoveryCodes(): void {
    if (this.securityForm.invalid || this.saving()) {
      this.securityForm.markAllAsTouched();
      return;
    }
    this.clearMessages();
    this.saving.set(true);
    const request = this.usingRecoveryCode()
      ? this.api.regenerateRecoveryCodes(
        this.securityForm.controls.password.value,
        undefined,
        this.securityForm.controls.code.value.trim(),
      )
      : this.api.regenerateRecoveryCodes(
        this.securityForm.controls.password.value,
        this.securityForm.controls.code.value.trim(),
      );
    request.pipe(finalize(() => this.saving.set(false))).subscribe({
      next: (response) => {
        this.securityForm.reset();
        this.recoveryCodes.set(response.recoveryCodes);
        this.successMessage.set('Recovery codes were replaced. Previous codes can no longer be used.');
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected setEmailOtp(enabled: boolean): void {
    if (this.securityForm.invalid || this.saving()) {
      this.securityForm.markAllAsTouched();
      return;
    }

    this.clearMessages();
    this.saving.set(true);
    const request = this.usingRecoveryCode()
      ? this.api.setEmailOtp(
        enabled,
        this.securityForm.controls.password.value,
        undefined,
        this.securityForm.controls.code.value.trim(),
      )
      : this.api.setEmailOtp(
        enabled,
        this.securityForm.controls.password.value,
        this.securityForm.controls.code.value.trim(),
      );
    request.pipe(finalize(() => this.saving.set(false))).subscribe({
      next: () => {
        this.emailOtpEnabled.set(enabled);
        this.securityForm.reset();
        this.successMessage.set(enabled
          ? 'Email sign-in fallback is enabled.'
          : 'Email sign-in fallback is disabled.');
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected disable(): void {
    if (this.securityForm.invalid || this.saving()) {
      this.securityForm.markAllAsTouched();
      return;
    }
    this.clearMessages();
    this.saving.set(true);
    const request = this.usingRecoveryCode()
      ? this.api.disable(
        this.securityForm.controls.password.value,
        undefined,
        this.securityForm.controls.code.value.trim(),
      )
      : this.api.disable(
        this.securityForm.controls.password.value,
        this.securityForm.controls.code.value.trim(),
      );
    request.pipe(finalize(() => this.saving.set(false))).subscribe({
      next: () => {
        this.auth.clearSession();
        void this.router.navigateByUrl('/login');
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected finishRecoveryCodeReview(): void {
    this.auth.logout().subscribe({
      next: () => void this.router.navigateByUrl('/login'),
      error: () => void this.router.navigateByUrl('/login'),
    });
  }

  private loadStatus(): void {
    this.api.getStatus().pipe(finalize(() => this.loading.set(false))).subscribe({
      next: (status) => {
        this.isEnabled.set(status.isEnabled);
        this.emailOtpEnabled.set(status.emailOtpEnabled);
        this.canEnableEmailOtp.set(status.canEnableEmailOtp);
        this.statusLoaded.set(true);
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  private clearMessages(): void {
    this.errorMessage.set(null);
    this.successMessage.set(null);
  }

  private generateQrCode(otpAuthUri: string): void {
    this.qrCodeDataUrl.set(null);
    this.qrCodeError.set(false);
    void toDataURL(otpAuthUri, { errorCorrectionLevel: 'M', margin: 2, width: 240 })
      .then((dataUrl) => this.qrCodeDataUrl.set(dataUrl))
      .catch((error: unknown) => {
        console.error('Authenticator QR code generation failed.', error);
        this.qrCodeError.set(true);
        this.errorMessage.set('QR code generation failed. You can still set up the app using the key below.');
      });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 400) return 'The code is invalid or expired. Check your authenticator app and try again.';
      if (error.status === 401) return 'The password or verification code could not be verified.';
      if (error.status === 409) return 'The authenticator setting has changed. Refresh this page and try again.';
      if (error.status === 0) return 'The service could not be reached. Check the connection and try again.';
      return `The request failed (HTTP ${error.status}). Try again or contact your administrator.`;
    }
    return 'The security request could not be completed. Try again.';
  }
}
