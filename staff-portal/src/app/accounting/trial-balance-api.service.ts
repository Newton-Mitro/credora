import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ChartAccountType, NormalBalance } from './chart-of-accounts-api.service';

export interface TrialBalanceRow {
  accountId: string;
  accountCode: string;
  accountName: string;
  accountType: ChartAccountType;
  normalBalance: NormalBalance;
  debitBalance: string;
  creditBalance: string;
}

export interface TrialBalance {
  rows: TrialBalanceRow[];
  totalDebits: string;
  totalCredits: string;
  isBalanced: boolean;
}

@Injectable({ providedIn: 'root' })
export class TrialBalanceApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/accounting/trial-balance';

  get(fromDate: string, toDate: string, search: string): Observable<TrialBalance> {
    const params: Record<string, string> = {};
    if (fromDate) params['fromDate'] = fromDate;
    if (toDate) params['toDate'] = toDate;
    if (search.trim()) params['search'] = search.trim();
    return this.http.get<TrialBalance>(this.baseUrl, { params });
  }
}
