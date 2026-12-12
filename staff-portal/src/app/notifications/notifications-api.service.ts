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
  deliveredAt: string | null;
  providerReference: string | null;
  lastError: string | null;
  createdAt: string;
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

  markSent(id: string, providerReference: string): Observable<NotificationMessage> {
    return this.http.post<NotificationMessage>(
      `${this.baseUrl}/messages/${id}/sent`,
      { providerReference: providerReference || null, error: null },
    );
  }

  markFailed(id: string, error: string): Observable<NotificationMessage> {
    return this.http.post<NotificationMessage>(
      `${this.baseUrl}/messages/${id}/failed`,
      { providerReference: null, error },
    );
  }
}
