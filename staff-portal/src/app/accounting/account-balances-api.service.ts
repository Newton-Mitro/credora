import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { ChartAccountType, NormalBalance } from './chart-of-accounts-api.service';

export interface AccountBalanceRow {
  accountId: string;
  accountCode: string;
  accountName: string;
  accountType: ChartAccountType;
  normalBalance: NormalBalance;
  openingBalance: string;
  periodDebits: string;
  periodCredits: string;
  closingBalance: string;
}

export interface AccountBalanceResponse {
  rows: AccountBalanceRow[];
}

@Injectable({ providedIn: 'root' })
export class AccountBalancesApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/accounting/account-balances';

  get(fromDate: string, toDate: string, search: string): Observable<AccountBalanceResponse> {
    const params: Record<string, string> = {};
    if (fromDate) params['fromDate'] = fromDate;
    if (toDate) params['toDate'] = toDate;
    if (search.trim()) params['search'] = search.trim();
    return this.http.get<AccountBalanceResponse>(this.baseUrl, { params });
  }
}
