import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export interface BranchBusinessDay {
  id: string;
  branchId: string;
  branchCode: string;
  branchName: string;
  businessDate: string;
  isClosed: boolean;
  openedAt: string;
  openedById: string | null;
  closedAt: string | null;
  closedById: string | null;
  closedByDisplayName: string | null;
  expectedCashTotal: string;
  countedCashTotal: string;
  cashVarianceTotal: string;
  tellerSessionCount: number;
  openTellerSessionCount: number;
  cashVarianceCount: number;
  cashVarianceAcknowledgementReason: string | null;
}

@Injectable({ providedIn: 'root' })
export class BranchBusinessDaysApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/branches/business-days';

  listPage(
    page: number,
    pageSize: number,
    branchId: string,
    includeAllBranches = false,
  ): Observable<PagedResult<BranchBusinessDay>> {
    const params: Record<string, string | number> = { page, pageSize };
    if (branchId) params['branchId'] = branchId;
    if (includeAllBranches) params['includeAllBranches'] = 'true';
    return this.http.get<PagedResult<BranchBusinessDay>>(`${this.baseUrl}/paged`, { params });
  }

  open(branchId: string | null, businessDate: string): Observable<BranchBusinessDay> {
    return this.http.post<BranchBusinessDay>(this.baseUrl, { branchId, businessDate });
  }

  close(id: string, cashVarianceAcknowledgementReason: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/${id}/close`, {
      cashVarianceAcknowledgementReason,
    });
  }
}
