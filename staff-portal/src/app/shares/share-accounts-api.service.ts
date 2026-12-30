import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export enum SharePurchaseStatus {
  PendingApproval = 0,
  Posted = 1,
  Rejected = 2,
}

export interface ShareAccount {
  id: string;
  memberId: string;
  memberNumber: string;
  customerId: string;
  customerName: string;
  shareProductId: string;
  shareProductName: string;
  shareClass: string;
  accountReference: string;
  currencyCode: string;
  currentUnits: number;
  currentValue: number;
  openedAt: string;
}

export interface SharePurchaseTransaction {
  id: string;
  shareAccountId: string;
  accountReference: string;
  memberId: string;
  memberNumber: string;
  customerName: string;
  shareProductId: string;
  shareProductName: string;
  tellerSessionId: string;
  branchName: string;
  businessDate: string;
  units: number;
  unitValue: number;
  amount: number;
  currencyCode: string;
  status: SharePurchaseStatus;
  reference: string;
  notes: string | null;
  recordedAt: string;
  recordedById: string;
  resolvedAt: string | null;
  resolvedById: string | null;
  rejectionReason: string | null;
  journalPostingId: string | null;
}

export interface ShareAccountOpenOptions {
  members: {
    id: string;
    customerId: string;
    memberNumber: string;
    customerName: string;
  }[];
  products: {
    id: string;
    code: string;
    name: string;
    shareClass: string;
    unitValue: number;
    currencyCode: string;
    minimumUnits: number | null;
    maximumUnits: number | null;
  }[];
}

export interface SharePurchaseOptions {
  accounts: {
    id: string;
    accountReference: string;
    memberId: string;
    memberNumber: string;
    customerName: string;
    shareProductId: string;
    shareProductName: string;
    shareClass: string;
    unitValue: number;
    currencyCode: string;
    minimumUnits: number | null;
    maximumUnits: number | null;
  }[];
}

@Injectable({ providedIn: 'root' })
export class ShareAccountsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/share-accounts';

  listAccountsPage(
    page: number,
    pageSize: number,
    search = '',
    customerId?: string,
  ): Observable<PagedResult<ShareAccount>> {
    return this.http.get<PagedResult<ShareAccount>>(`${this.baseUrl}/paged`, {
      params: { page, pageSize, search, ...(customerId ? { customerId } : {}) },
    });
  }

  listTransactionsPage(
    page: number,
    pageSize: number,
    customerId?: string,
  ): Observable<PagedResult<SharePurchaseTransaction>> {
    return this.http.get<PagedResult<SharePurchaseTransaction>>(`${this.baseUrl}/transactions/paged`, {
      params: { page, pageSize, ...(customerId ? { customerId } : {}) },
    });
  }

  openOptions(): Observable<ShareAccountOpenOptions> {
    return this.http.get<ShareAccountOpenOptions>(`${this.baseUrl}/open-options`);
  }

  purchaseOptions(): Observable<SharePurchaseOptions> {
    return this.http.get<SharePurchaseOptions>(`${this.baseUrl}/purchase-options`);
  }

  openAccount(memberId: string, shareProductId: string): Observable<ShareAccount> {
    return this.http.post<ShareAccount>(this.baseUrl, { memberId, shareProductId });
  }

  createPurchase(
    shareAccountId: string,
    tellerSessionId: string,
    units: string,
    notes: string,
    idempotencyKey: string,
  ): Observable<SharePurchaseTransaction> {
    return this.http.post<SharePurchaseTransaction>(`${this.baseUrl}/purchases`, {
      shareAccountId,
      tellerSessionId,
      units,
      notes,
      idempotencyKey,
    });
  }

  approvePurchase(id: string): Observable<SharePurchaseTransaction> {
    return this.http.post<SharePurchaseTransaction>(`${this.baseUrl}/transactions/${id}/approve`, {});
  }

  rejectPurchase(id: string, reason: string): Observable<SharePurchaseTransaction> {
    return this.http.post<SharePurchaseTransaction>(`${this.baseUrl}/transactions/${id}/reject`, { reason });
  }
}
