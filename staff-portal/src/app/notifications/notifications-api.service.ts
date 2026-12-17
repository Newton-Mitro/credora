import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export enum NotificationChannel {
  Email = 0,
  Sms = 1,
  Push = 2,
}

export interface NotificationTemplate {
  id: string;
  code: string;
  name: string;
  channel: NotificationChannel;
  subject: string;
  body: string;
  isActive: boolean;
}

export interface NotificationMessage {
  id: string;
  channel: NotificationChannel;
  recipient: string;
  subject: string;
  status: string;
  attemptCount: number;
  nextAttemptAt: string | null;
  processingStartedAt: string | null;
  deliveredAt: string | null;
  providerReference: string | null;
  lastError: string | null;
  deliveryOutcomeUnknown: boolean;
  createdAt: string;
}

export interface NotificationDeliveryAttempt {
  id: string;
  attemptNumber: number;
  outcome: string;
  startedAt: string;
  completedAt: string | null;
  providerReference: string | null;
  error: string | null;
}

@Injectable({ providedIn: 'root' })
export class NotificationsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/notifications';

  templates(): Observable<NotificationTemplate[]> {
    return this.http.get<NotificationTemplate[]>(`${this.baseUrl}/templates`);
  }

  createTemplate(payload: {
    code: string;
    name: string;
    channel: NotificationChannel;
    subject: string;
    body: string;
  }): Observable<NotificationTemplate> {
    return this.http.post<NotificationTemplate>(`${this.baseUrl}/templates`, payload);
  }

  messages(): Observable<NotificationMessage[]> {
    return this.http.get<NotificationMessage[]>(`${this.baseUrl}/messages`);
  }

  enqueue(payload: {
    templateId: string | null;
    channel: NotificationChannel;
    recipient: string;
    subject: string;
    body: string;
    idempotencyKey: string;
  }): Observable<NotificationMessage> {
    return this.http.post<NotificationMessage>(`${this.baseUrl}/messages`, payload);
  }

  attempts(id: string): Observable<NotificationDeliveryAttempt[]> {
    return this.http.get<NotificationDeliveryAttempt[]>(`${this.baseUrl}/messages/${id}/attempts`);
  }

  retry(id: string): Observable<NotificationMessage> {
    return this.http.post<NotificationMessage>(`${this.baseUrl}/messages/${id}/retry`, {});
  }

  resolveOutcome(id: string, delivered: boolean, providerReference: string | null): Observable<NotificationMessage> {
    return this.http.post<NotificationMessage>(
      `${this.baseUrl}/messages/${id}/resolve-outcome`,
      { delivered, providerReference },
    );
  }
}
