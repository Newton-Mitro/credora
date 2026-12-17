import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export enum PaymentMethod {
  Cash = 0,
  Bank = 1,
  Cheque = 2,
  MobileFinancialService = 3,
  Gateway = 4,
}

export enum PaymentStatus {
  Pending = 0,
  Confirmed = 1,
  Rejected = 2,
  Reversed = 3,
}

export interface PaymentTransaction {
  id: string;
  customerId: string | null;
  depositAccountId: string | null;
  method: PaymentMethod;
  amount: string;
  currencyCode: string;
  reference: string;
  providerName: string | null;
  providerReference: string | null;
  status: PaymentStatus;
  requestedAt: string;
  requestedById: string;
  resolvedAt: string | null;
  resolvedById: string | null;
  notes: string | null;
  rejectionReason: string | null;
  isReconciled: boolean;
  reconciledAt: string | null;
  reconciledById: string | null;
  reconciliationReference: string | null;
}

export interface CreatePaymentRequest {
  customerId: string | null;
  depositAccountId: string | null;
  method: PaymentMethod;
  amount: string;
  currencyCode: string;
  providerName: string | null;
  providerReference: string | null;
  idempotencyKey: string;
  notes: string | null;
}

@Injectable({ providedIn: 'root' })
export class PaymentsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/payments';

  listPage(page: number, pageSize: number): Observable<PagedResult<PaymentTransaction>> {
    return this.http.get<PagedResult<PaymentTransaction>>(`${this.baseUrl}/paged`, {
      params: { page, pageSize },
    });
  }

  create(request: CreatePaymentRequest): Observable<PaymentTransaction> {
    return this.http.post<PaymentTransaction>(this.baseUrl, request);
  }

  confirm(id: string, notes: string | null): Observable<PaymentTransaction> {
    return this.http.post<PaymentTransaction>(`${this.baseUrl}/${id}/confirm`, { notes });
  }

  reject(id: string, reason: string): Observable<PaymentTransaction> {
    return this.http.post<PaymentTransaction>(`${this.baseUrl}/${id}/reject`, { reason });
  }

  reconcile(id: string, reconciliationReference: string): Observable<PaymentTransaction> {
    return this.http.post<PaymentTransaction>(`${this.baseUrl}/${id}/reconcile`, {
      reconciliationReference,
    });
  }
}
