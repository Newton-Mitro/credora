import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export interface TellerSession {
  id: string;
  branchBusinessDayId: string;
  branchId: string;
  branchCode: string;
  branchName: string;
  businessDate: string;
  tellerUserId: string;
  tellerDisplayName: string;
  openedAt: string;
  openingCash: string;
  expectedClosingCash: string;
  currencyCode: string;
  isClosed: boolean;
  closedAt: string | null;
  closedById: string | null;
  closingCash: string | null;
  cashVariance: string | null;
  varianceReason: string | null;
}

export interface TellerCashTransfer {
  id: string;
  branchBusinessDayId: string;
  branchCode: string;
  branchName: string;
  businessDate: string;
  fromTellerSessionId: string;
  fromTellerUserId: string;
  toTellerSessionId: string;
  toTellerUserId: string;
  amount: string;
  currencyCode: string;
  reason: string;
  status: 'Pending' | 'Accepted' | 'Cancelled';
  requestedAt: string;
  requestedById: string;
  resolvedAt: string | null;
  resolvedById: string | null;
  fromTellerDisplayName: string | null;
  toTellerDisplayName: string | null;
}

@Injectable({ providedIn: 'root' })
export class TellerSessionsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/branches/teller-sessions';

  listPage(
    page: number,
    pageSize: number,
    branchId: string,
    includeAllBranches = false,
  ): Observable<PagedResult<TellerSession>> {
    const params: Record<string, string | number> = { page, pageSize };
    if (branchId) params['branchId'] = branchId;
    if (includeAllBranches) params['includeAllBranches'] = 'true';
    return this.http.get<PagedResult<TellerSession>>(`${this.baseUrl}/paged`, { params });
  }

  open(branchBusinessDayId: string, openingCash: string): Observable<TellerSession> {
    return this.http.post<TellerSession>(this.baseUrl, { branchBusinessDayId, openingCash });
  }

  close(id: string, closingCash: string, varianceReason: string): Observable<TellerSession> {
    return this.http.post<TellerSession>(`${this.baseUrl}/${id}/close`, { closingCash, varianceReason });
  }

  listCashTransfersPage(
    page: number,
    pageSize: number,
    branchId: string,
    includeAllBranches = false,
  ): Observable<PagedResult<TellerCashTransfer>> {
    const params: Record<string, string | number> = { page, pageSize };
    if (branchId) params['branchId'] = branchId;
    if (includeAllBranches) params['includeAllBranches'] = 'true';
    return this.http.get<PagedResult<TellerCashTransfer>>(`${this.baseUrl}/cash-transfers/paged`, { params });
  }

  createCashTransfer(
    fromTellerSessionId: string,
    toTellerSessionId: string,
    amount: string,
    reason: string,
  ): Observable<TellerCashTransfer> {
    return this.http.post<TellerCashTransfer>(`${this.baseUrl}/cash-transfers`, {
      fromTellerSessionId,
      toTellerSessionId,
      amount,
      reason,
    });
  }

  acceptCashTransfer(id: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/cash-transfers/${id}/accept`, {});
  }

  cancelCashTransfer(id: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/cash-transfers/${id}/cancel`, {});
  }
}
