import { HttpClient, HttpParams } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export interface AuditEvent {
  id: string;
  actorUserId: string | null;
  actorName: string;
  httpMethod: string;
  routeTemplate: string;
  resourceType: string;
  resourceId: string | null;
  action: string;
  statusCode: number;
  ipAddress: string | null;
  userAgent: string | null;
  occurredAt: string;
}

@Injectable({ providedIn: 'root' })
export class AuditApiService {
  private readonly http = inject(HttpClient);

  list(page: number, pageSize: number, resourceType: string, actor: string): Observable<PagedResult<AuditEvent>> {
    let params = new HttpParams()
      .set('page', page)
      .set('pageSize', pageSize);
    if (resourceType) params = params.set('resourceType', resourceType);
    if (actor) params = params.set('actor', actor);
    return this.http.get<PagedResult<AuditEvent>>('/api/v1/audit', { params });
  }
}
