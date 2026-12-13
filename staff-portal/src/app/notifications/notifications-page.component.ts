import { Component, computed, effect, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { AuthService } from '../auth/auth.service';
import {
  NotificationChannel,
  NotificationMessage,
  NotificationsApiService,
  NotificationTemplate,
} from './notifications-api.service';

@Component({
  selector: 'app-notifications-page',
  imports: [RouterLink],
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
  constructor() {
    if (this.route.snapshot.data['section'] === 'messages') {
      this.activeSection.set('messages');
    }
    const successMessage = window.history.state?.successMessage;
    if (typeof successMessage === 'string') this.success.set(successMessage);
    effect(() => {
      const organizationId = this.auth.activeOrganizationId();
      if (organizationId && this.canRead()) this.load();
      else {
        this.templates.set([]);
        this.messages.set([]);
      }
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
