import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export enum ShareDividendMethod {
  DeclaredRate = 0,
  PatronageBased = 1,
}

export interface ShareProduct {
  id: string;
  code: string;
  name: string;
  shareClass: string;
  unitValue: number;
  currencyCode: string;
  isActive: boolean;
  minimumSubscriptionUnits: number | null;
  maximumSubscriptionUnits: number | null;
  transferAllowed: boolean | null;
  redemptionAllowed: boolean | null;
  minimumHoldingPeriodDays: number | null;
  dividendMethod: ShareDividendMethod | null;
  dividendRatePercent: number | null;
  createdAt: string;
}

export interface ShareProductPolicyVersion {
  id: string;
  shareProductId: string;
  shareClass: string;
  unitValue: number;
  minimumSubscriptionUnits: number | null;
  maximumSubscriptionUnits: number | null;
  transferAllowed: boolean | null;
  redemptionAllowed: boolean | null;
  minimumHoldingPeriodDays: number | null;
  dividendMethod: ShareDividendMethod | null;
  dividendRatePercent: number | null;
  effectiveFrom: string;
  effectiveTo: string | null;
  createdAt: string;
  createdById: string | null;
}

export interface ShareProductPayload {
  name: string;
  shareClass: string;
  unitValue: number;
  minimumSubscriptionUnits: number | null;
  maximumSubscriptionUnits: number | null;
  transferAllowed: boolean | null;
  redemptionAllowed: boolean | null;
  minimumHoldingPeriodDays: number | null;
  dividendMethod: ShareDividendMethod | null;
  dividendRatePercent: number | null;
  policyEffectiveFrom: string | null;
}

export interface CreateShareProductPayload extends ShareProductPayload {
  code: string;
}

@Injectable({ providedIn: 'root' })
export class ShareProductsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/share-products';

  list(): Observable<ShareProduct[]> {
    return this.http.get<ShareProduct[]>(this.baseUrl);
  }

  listPage(page: number, pageSize: number): Observable<PagedResult<ShareProduct>> {
    return this.http.get<PagedResult<ShareProduct>>(`${this.baseUrl}/paged`, {
      params: { page, pageSize },
    });
  }

  getById(id: string): Observable<ShareProduct> {
    return this.http.get<ShareProduct>(`${this.baseUrl}/${id}`);
  }

  getPolicyHistory(id: string): Observable<ShareProductPolicyVersion[]> {
    return this.http.get<ShareProductPolicyVersion[]>(`${this.baseUrl}/${id}/policy-history`);
  }

  create(payload: CreateShareProductPayload): Observable<ShareProduct> {
    return this.http.post<ShareProduct>(this.baseUrl, payload);
  }

  update(id: string, payload: ShareProductPayload): Observable<ShareProduct> {
    return this.http.put<ShareProduct>(`${this.baseUrl}/${id}`, payload);
  }

  setActive(id: string, isActive: boolean): Observable<ShareProduct> {
    return this.http.patch<ShareProduct>(`${this.baseUrl}/${id}/active`, { isActive });
  }
}
