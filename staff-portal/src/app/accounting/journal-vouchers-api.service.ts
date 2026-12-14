import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export enum JournalEntrySide {
  Debit = 0,
  Credit = 1,
}

export enum JournalVoucherStatus {
  Draft = 0,
  Posted = 1,
}

export interface JournalVoucherLine {
  id: string;
  chartOfAccountId: string;
  accountCode: string;
  accountName: string;
  side: JournalEntrySide;
  amount: string;
  description: string | null;
}

export interface JournalVoucher {
  id: string;
  branchId: string | null;
  transactionDate: string;
  description: string;
  reference: string | null;
  currencyCode: string;
  status: JournalVoucherStatus;
  postingDate: string | null;
  postedAt: string | null;
  postedById: string | null;
  reversalOfVoucherId: string | null;
  reversalReason: string | null;
  reversalVoucherId: string | null;
  reversalVoucherStatus: JournalVoucherStatus | null;
  totalDebits: string;
  totalCredits: string;
  lines: JournalVoucherLine[];
}

export interface JournalVoucherLinePayload {
  chartOfAccountId: string;
  side: JournalEntrySide;
  amount: string;
  description: string | null;
}

export interface JournalVoucherPayload {
  branchId: string | null;
  transactionDate: string;
  description: string;
  reference: string | null;
  lines: JournalVoucherLinePayload[];
}

export interface JournalVoucherPostingPayload {
  postingDate: string;
  idempotencyKey: string;
  branchId: string | null;
}

export interface JournalVoucherReversalPayload {
  transactionDate: string;
  reason: string;
}

@Injectable({ providedIn: 'root' })
export class JournalVouchersApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/accounting/journal-vouchers';

  listPage(page: number, pageSize: number): Observable<PagedResult<JournalVoucher>> {
    return this.http.get<PagedResult<JournalVoucher>>(`${this.baseUrl}/paged`, {
      params: { page, pageSize },
    });
  }

  get(id: string): Observable<JournalVoucher> {
    return this.http.get<JournalVoucher>(`${this.baseUrl}/${id}`);
  }

  create(payload: JournalVoucherPayload): Observable<JournalVoucher> {
    return this.http.post<JournalVoucher>(this.baseUrl, payload);
  }

  update(id: string, payload: JournalVoucherPayload): Observable<JournalVoucher> {
    return this.http.put<JournalVoucher>(`${this.baseUrl}/${id}`, payload);
  }

  discard(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/${id}`);
  }

  post(id: string, payload: JournalVoucherPostingPayload): Observable<JournalVoucher> {
    return this.http.post<JournalVoucher>(`${this.baseUrl}/${id}/post`, payload);
  }

  createReversal(id: string, payload: JournalVoucherReversalPayload): Observable<JournalVoucher> {
    return this.http.post<JournalVoucher>(`${this.baseUrl}/${id}/reversal`, payload);
  }
}
