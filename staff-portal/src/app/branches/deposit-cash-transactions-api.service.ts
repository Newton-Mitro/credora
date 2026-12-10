import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export enum DepositCashTransactionType {
  Deposit = 0,
  Withdrawal = 1,
}

export enum DepositCashTransactionStatus {
  PendingApproval = 0,
  Posted = 1,
  Rejected = 2,
}

export interface DepositCashTransaction {
  id: string;
  tellerSessionId: string;
  branchId: string;
  branchCode: string;
  branchName: string;
  businessDate: string;
  depositAccountId: string;
  accountReference: string;
  customerName: string;
  productName: string;
  currencyCode: string;
  type: DepositCashTransactionType;
  amount: string;
  status: DepositCashTransactionStatus;
  reference: string;
  notes: string | null;
  recordedAt: string;
  recordedById: string;
  resolvedAt: string | null;
  resolvedById: string | null;
  rejectionReason: string | null;
  journalPostingId: string | null;
}

@Injectable({ providedIn: 'root' })
export class DepositCashTransactionsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/branches/teller-cash-transactions';

  listPage(page: number, pageSize: number, branchId = ''): Observable<PagedResult<DepositCashTransaction>> {
    return this.http.get<PagedResult<DepositCashTransaction>>(`${this.baseUrl}/paged`, {
      params: { page, pageSize, branchId },
    });
  }

  create(
    tellerSessionId: string,
    depositAccountId: string,
    type: DepositCashTransactionType,
    amount: string,
    idempotencyKey: string,
    notes: string,
  ): Observable<DepositCashTransaction> {
    return this.http.post<DepositCashTransaction>(this.baseUrl, {
      tellerSessionId,
      depositAccountId,
      type,
      amount,
      idempotencyKey,
      notes: notes || null,
    });
  }

  approve(id: string): Observable<DepositCashTransaction> {
    return this.http.post<DepositCashTransaction>(`${this.baseUrl}/${id}/approve`, {});
  }

  reject(id: string, reason: string): Observable<DepositCashTransaction> {
    return this.http.post<DepositCashTransaction>(`${this.baseUrl}/${id}/reject`, { reason });
  }
}
