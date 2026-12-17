import { Component, computed, effect, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import {
  NotificationChannel,
  NotificationDeliveryAttempt,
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
  protected readonly attemptsByMessage = signal<Record<string, NotificationDeliveryAttempt[]>>({});
  protected readonly expandedMessageId = signal<string | null>(null);
  protected readonly loadingAttemptIds = signal<Set<string>>(new Set());
  protected readonly attemptErrors = signal<Record<string, string>>({});
  protected readonly retryingMessageId = signal<string | null>(null);
  protected readonly resolvingMessageId = signal<string | null>(null);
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

  protected toggleAttempts(messageId: string): void {
    if (this.expandedMessageId() === messageId) {
      this.expandedMessageId.set(null);
      return;
    }
    this.expandedMessageId.set(messageId);
    this.loadAttempts(messageId);
  }

  protected retry(message: NotificationMessage): void {
    if (!this.canRetry(message) || this.retryingMessageId()) return;
    this.retryingMessageId.set(message.id);
    this.api.retry(message.id).pipe(
      finalize(() => this.retryingMessageId.set(null)),
    ).subscribe({
      next: (updated) => {
        this.replaceMessage(updated);
        this.success.set('Notification queued for another delivery attempt.');
      },
      error: (error) => this.error.set(this.describeError(error)),
    });
  }

  protected canRetry(message: NotificationMessage): boolean {
    return message.status === 'Failed' &&
      !message.deliveryOutcomeUnknown &&
      message.attemptCount < 5;
  }

  protected retryLabel(message: NotificationMessage): string {
    return this.retryingMessageId() === message.id ? 'Retrying…' : 'Retry now';
  }

  protected resolveOutcome(message: NotificationMessage, delivered: boolean): void {
    if (!this.canManage() || !message.deliveryOutcomeUnknown || this.resolvingMessageId()) return;
    this.resolvingMessageId.set(message.id);
    this.api.resolveOutcome(message.id, delivered, null).pipe(
      finalize(() => this.resolvingMessageId.set(null)),
    ).subscribe({
      next: (updated) => {
        this.replaceMessage(updated);
        this.success.set(delivered
          ? 'Delivery confirmed with the provider.'
          : 'Non-delivery confirmed. You can retry this message if attempts remain.');
        this.retryAttempts(message.id);
      },
      error: (error) => this.error.set(this.describeError(error)),
    });
  }

  protected retryAttempts(messageId: string): void {
    this.attemptsByMessage.update((items) => {
      const next = { ...items };
      delete next[messageId];
      return next;
    });
    this.loadAttempts(messageId);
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

  private loadAttempts(messageId: string): void {
    if (this.attemptsByMessage()[messageId] || this.loadingAttemptIds().has(messageId)) return;
    this.loadingAttemptIds.update((ids) => new Set(ids).add(messageId));
    this.attemptErrors.update((errors) => {
      const next = { ...errors };
      delete next[messageId];
      return next;
    });
    this.api.attempts(messageId).pipe(
      finalize(() => this.loadingAttemptIds.update((ids) => {
        const next = new Set(ids);
        next.delete(messageId);
        return next;
      })),
    ).subscribe({
      next: (attempts) => this.attemptsByMessage.update((items) => ({
        ...items,
        [messageId]: attempts,
      })),
      error: (error) => this.attemptErrors.update((errors) => ({
        ...errors,
        [messageId]: this.describeError(error),
      })),
    });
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
