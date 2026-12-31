import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';
import { DepositProductType } from './deposit-products-api.service';

export enum DepositAccountStatus {
  PendingApproval = 0,
  Active = 1,
  Declined = 2,
}

export enum DepositAccountDecision {
  Approved = 0,
  Rejected = 1,
}

export interface DepositAccountOpeningDecision {
  decision: DepositAccountDecision;
  approverUserId: string;
  decidedAt: string;
  notes: string;
  approverDisplayName: string | null;
}

export interface DepositAccount {
  id: string;
  branchId: string | null;
  customerId: string;
  customerName: string;
  depositProductId: string;
  depositProductName: string;
  depositProductType: DepositProductType;
  accountReference: string;
  currencyCode: string;
  openingBalance: number;
  currentBalance: number;
  depositProductPolicyVersionId: string;
  status: DepositAccountStatus;
  createdAt: string;
  createdById: string | null;
  openingDecision: DepositAccountOpeningDecision | null;
}

@Injectable({ providedIn: 'root' })
export class DepositAccountsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/deposit-accounts';

  listPage(
    page: number,
    pageSize: number,
    search = '',
    customerId?: string,
  ): Observable<PagedResult<DepositAccount>> {
    return this.http.get<PagedResult<DepositAccount>>(`${this.baseUrl}/paged`, {
      params: { page, pageSize, search, ...(customerId ? { customerId } : {}) },
    });
  }

  open(
    customerId: string,
    depositProductId: string,
    branchId: string | null,
  ): Observable<DepositAccount> {
    return this.http.post<DepositAccount>(this.baseUrl, {
      customerId,
      depositProductId,
      branchId,
    });
  }

  recordOpeningDecision(
    id: string,
    decision: DepositAccountDecision,
    notes: string,
  ): Observable<DepositAccount> {
    return this.http.post<DepositAccount>(`${this.baseUrl}/${id}/opening-decision`, { decision, notes });
  }
}
