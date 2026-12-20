import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal, ViewChild } from '@angular/core';
import {
  FormControl,
  FormGroup,
  FormsModule,
  ReactiveFormsModule,
  ValidatorFn,
  Validators,
} from '@angular/forms';
import { Router } from '@angular/router';
import { finalize, switchMap } from 'rxjs';
import { AppIconComponent } from '../shared/app-icon.component';
import { FileFieldComponent } from '../shared/forms/file-field.component';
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
  imports: [FormsModule, ReactiveFormsModule, AppIconComponent, FileFieldComponent, TextFieldComponent],
  templateUrl: './account-profile-page.component.html',
})
export class AccountProfilePageComponent {
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthService);
  @ViewChild(FileFieldComponent) private profilePhotoField?: FileFieldComponent;
  protected readonly saving = signal(false);
  protected readonly savingProfile = signal(false);
  protected readonly savingPhoto = signal(false);
  protected selectedPhoto: File | null = null;
  protected readonly requestingEmailChange = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly profileError = signal<string | null>(null);
  protected readonly photoError = signal<string | null>(null);
  protected readonly emailMessage = signal<string | null>(null);
  protected readonly accountType = computed(() =>
    this.auth.currentUser()?.isPlatformAdministrator ? 'Platform administrator' : 'Organization staff',
  );
  protected readonly profileForm = new FormGroup({
    displayName: new FormControl(this.auth.currentUser()?.displayName ?? '', {
      nonNullable: true,
      validators: [Validators.required, Validators.minLength(2), Validators.maxLength(100)],
    }),
  });
  protected readonly emailForm = new FormGroup({
    email: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.email, Validators.maxLength(256)],
    }),
    currentPassword: new FormControl('', {
      nonNullable: true,
      validators: [Validators.required, Validators.maxLength(256)],
    }),
  });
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
  protected updateProfile(): void {
    if (this.savingProfile()) return;
    if (this.profileForm.invalid) {
      this.profileForm.markAllAsTouched();
      return;
    }

    this.profileError.set(null);
    this.savingProfile.set(true);
    const displayName = this.profileForm.controls.displayName.value.trim();
    this.auth.updateAccountProfile(displayName)
      .pipe(
        switchMap(() => this.auth.loadCurrentUser()),
        finalize(() => this.savingProfile.set(false)),
      )
      .subscribe({
        next: (user) => {
          this.profileForm.controls.displayName.setValue(user.displayName);
        },
        error: (error: unknown) => this.profileError.set(this.describeError(error, 'The profile could not be updated.')),
      });
  }

  protected onPhotoSelected(photo: File | null): void {
    if (!photo) return;
    this.profilePhotoField?.clear();
    this.selectedPhoto = null;
    if (!['image/jpeg', 'image/png'].includes(photo.type)) {
      this.photoError.set('Choose a JPEG or PNG image.');
      return;
    }
    if (photo.size === 0 || photo.size > 3 * 1024 * 1024) {
      this.photoError.set('The profile photo must be smaller than 3 MiB.');
      return;
    }

    this.photoError.set(null);
    this.savingPhoto.set(true);
    this.auth.uploadProfilePhoto(photo)
      .pipe(finalize(() => this.savingPhoto.set(false)))
      .subscribe({
        next: () => this.auth.refreshProfilePhoto(),
        error: (error: unknown) => this.photoError.set(this.describeError(error, 'The photo could not be updated.')),
      });
  }

  protected deletePhoto(): void {
    if (this.savingPhoto()) return;
    this.photoError.set(null);
    this.savingPhoto.set(true);
    this.auth.deleteProfilePhoto()
      .pipe(finalize(() => this.savingPhoto.set(false)))
      .subscribe({
        next: () => this.auth.clearProfilePhoto(),
        error: (error: unknown) => this.photoError.set(this.describeError(error, 'The photo could not be removed.')),
      });
  }

  protected requestEmailChange(): void {
    if (this.requestingEmailChange()) return;
    if (this.emailForm.invalid) {
      this.emailForm.markAllAsTouched();
      return;
    }

    this.emailMessage.set(null);
    this.profileError.set(null);
    this.requestingEmailChange.set(true);
    const { email, currentPassword } = this.emailForm.getRawValue();
    this.auth.requestEmailChange(email.trim(), currentPassword)
      .pipe(finalize(() => this.requestingEmailChange.set(false)))
      .subscribe({
        next: () => {
          this.emailForm.controls.currentPassword.setValue('');
          this.emailMessage.set(`A verification link was sent to ${email.trim()}. Your current email stays active until you confirm it.`);
        },
        error: (error: unknown) => this.profileError.set(this.describeError(error, 'The email change could not be requested.')),
      });
  }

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
        error: (error: unknown) => this.errorMessage.set(this.describeError(error, 'The password could not be changed. Please try again.')),
      });
  }

  private describeError(error: unknown, fallback: string): string {
    if (!(error instanceof HttpErrorResponse)) return fallback;
    if (typeof error.error === 'string') return error.error;
    if (Array.isArray(error.error)) {
      const messages = error.error.filter((message): message is string => typeof message === 'string');
      if (messages.length > 0) return messages.join(' ');
    }
    if (error.status === 401) return 'Your session has expired. Sign in again and retry.';
    if (error.status === 423) return 'This account is temporarily locked. Try again later.';
    return fallback;
  }
}
