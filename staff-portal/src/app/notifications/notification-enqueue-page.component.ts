import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { SelectFieldComponent, SelectFieldOption } from '../shared/forms/select-field.component';
import { TextareaFieldComponent } from '../shared/forms/textarea-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { NotificationChannel, NotificationsApiService } from './notifications-api.service';

@Component({
  selector: 'app-notification-enqueue-page',
  imports: [FormsModule, RouterLink, SelectFieldComponent, TextareaFieldComponent, TextFieldComponent],
  templateUrl: './notification-enqueue-page.component.html',
})
export class NotificationEnqueuePageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(NotificationsApiService);
  private readonly router = inject(Router);
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly canManage = computed(() =>
    this.auth.hasActiveOrganizationPermission('notifications.manage'),
  );
  protected readonly channels: readonly SelectFieldOption[] = [
    { value: NotificationChannel.Email, label: 'Email' },
    { value: NotificationChannel.Sms, label: 'SMS' },
    { value: NotificationChannel.Push, label: 'Push' },
  ];
  protected draft = {
    channel: NotificationChannel.Email,
    recipient: '',
    subject: '',
    body: '',
  };

  protected enqueue(form: NgForm): void {
    if (form.invalid || !this.canManage() || this.saving()) {
      form.control.markAllAsTouched();
      return;
    }

    this.saving.set(true);
    this.error.set(null);
    this.api.enqueue({
      templateId: null,
      ...this.draft,
      idempotencyKey: crypto.randomUUID(),
    }).pipe(finalize(() => this.saving.set(false))).subscribe({
      next: () => this.router.navigate(['/notifications/delivery'], {
        state: { successMessage: 'Notification queued.' },
      }),
      error: (error: unknown) => this.error.set(this.describeError(error)),
    });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse && typeof error.error === 'string') {
      return error.error;
    }
    return 'Notification could not be queued.';
  }
}
