import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export interface AccountingPeriod {
  id: string;
  code: string;
  name: string;
  startDate: string;
  endDate: string;
  isClosed: boolean;
  closedAt: string | null;
  closedById: string | null;
  createdById: string | null;
}

export interface CreateAccountingPeriodPayload {
  code: string;
  name: string;
  startDate: string;
  endDate: string;
}

@Injectable({ providedIn: 'root' })
export class AccountingPeriodsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/accounting/periods';

  listPage(page: number, pageSize: number): Observable<PagedResult<AccountingPeriod>> {
    return this.http.get<PagedResult<AccountingPeriod>>(`${this.baseUrl}/paged`, {
      params: { page, pageSize },
    });
  }

  create(payload: CreateAccountingPeriodPayload): Observable<AccountingPeriod> {
    return this.http.post<AccountingPeriod>(this.baseUrl, payload);
  }

  close(id: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/close`, {});
  }
}
