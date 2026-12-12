import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextareaFieldComponent } from '../shared/forms/textarea-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import {
  NotificationChannel,
  NotificationMessage,
  NotificationsApiService,
  NotificationTemplate,
} from './notifications-api.service';

@Component({
  selector: 'app-notifications-page',
  imports: [FormsModule, SelectFieldComponent, TextareaFieldComponent, TextFieldComponent],
  templateUrl: './notifications-page.component.html',
})
export class NotificationsPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(NotificationsApiService);
  private readonly route = inject(ActivatedRoute);
  protected readonly templates = signal<NotificationTemplate[]>([]);
  protected readonly messages = signal<NotificationMessage[]>([]);
  protected readonly activeSection = signal<'templates' | 'messages'>('templates');
  protected readonly pageTitle = computed(() =>
    this.activeSection() === 'templates' ? 'Notification templates' : 'Delivery log',
  );
  protected readonly isSaving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly success = signal<string | null>(null);
  protected readonly canManage = computed(() =>
    this.auth.hasActiveOrganizationPermission('notifications.manage'),
  );
  protected readonly canRead = computed(() =>
    this.canManage() || this.auth.hasActiveOrganizationPermission('notifications.read'),
  );
  protected readonly channels = [
    { value: NotificationChannel.Email, label: 'Email' },
    { value: NotificationChannel.Sms, label: 'SMS' },
    { value: NotificationChannel.Push, label: 'Push' },
  ];
  protected templateDraft = {
    code: '',
    name: '',
    channel: NotificationChannel.Email,
    subject: '',
    body: '',
  };
  protected messageDraft = {
    channel: NotificationChannel.Email,
    recipient: '',
    subject: '',
    body: '',
  };

  constructor() {
    if (this.route.snapshot.data['section'] === 'messages') {
      this.activeSection.set('messages');
    }
    effect(() => {
      const organizationId = this.auth.activeOrganizationId();
      if (organizationId && this.canRead()) this.load();
      else {
        this.templates.set([]);
        this.messages.set([]);
      }
    });
  }

  protected saveTemplate(): void {
    if (!this.canManage() || this.isSaving()) return;
    this.isSaving.set(true);
    this.clearMessages();
    this.api.createTemplate({ ...this.templateDraft }).pipe(finalize(() => this.isSaving.set(false))).subscribe({
      next: (template) => {
        this.templates.update((items) => [...items, template].sort((a, b) => a.name.localeCompare(b.name)));
        this.templateDraft = { code: '', name: '', channel: NotificationChannel.Email, subject: '', body: '' };
        this.success.set('Notification template created.');
      },
      error: (error) => this.error.set(this.describeError(error)),
    });
  }

  protected enqueueMessage(): void {
    if (!this.canManage() || this.isSaving()) return;
    this.isSaving.set(true);
    this.clearMessages();
    this.api.enqueue({
      templateId: null,
      ...this.messageDraft,
      idempotencyKey: crypto.randomUUID(),
    }).pipe(finalize(() => this.isSaving.set(false))).subscribe({
      next: (message) => {
        this.messages.update((items) => [message, ...items]);
        this.messageDraft = { channel: NotificationChannel.Email, recipient: '', subject: '', body: '' };
        this.success.set('Notification queued.');
      },
      error: (error) => this.error.set(this.describeError(error)),
    });
  }

  protected markSent(message: NotificationMessage): void {
    this.api.markSent(message.id, '').subscribe({
      next: (updated) => this.replaceMessage(updated),
      error: (error) => this.error.set(this.describeError(error)),
    });
  }

  protected markFailed(message: NotificationMessage): void {
    this.api.markFailed(message.id, 'Delivery provider reported a failure').subscribe({
      next: (updated) => this.replaceMessage(updated),
      error: (error) => this.error.set(this.describeError(error)),
    });
  }

  protected channelLabel(channel: NotificationChannel): string {
    return this.channels.find((item) => item.value === channel)?.label ?? 'Unknown';
  }

  private load(): void {
    if (this.activeSection() === 'templates') {
      this.api.templates().subscribe({
        next: (templates) => this.templates.set(templates),
        error: (error) => this.error.set(this.describeError(error)),
      });
    } else {
      this.api.messages().subscribe({
        next: (messages) => this.messages.set(messages),
        error: (error) => this.error.set(this.describeError(error)),
      });
    }
  }

  private replaceMessage(updated: NotificationMessage): void {
    this.messages.update((items) => items.map((item) => item.id === updated.id ? updated : item));
  }

  private clearMessages(): void {
    this.error.set(null);
    this.success.set(null);
  }

  private describeError(error: unknown): string {
    if (typeof error === 'object' && error !== null && 'error' in error) {
      const body = (error as { error?: unknown }).error;
      if (typeof body === 'string') return body;
      if (body && typeof body === 'object' && 'detail' in body) {
        const detail = (body as { detail?: unknown }).detail;
        if (typeof detail === 'string') return detail;
      }
    }
    return 'The notification operation could not be completed.';
  }
}
