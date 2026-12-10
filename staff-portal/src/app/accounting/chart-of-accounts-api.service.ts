import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export enum ChartAccountType {
  Asset = 0,
  Liability = 1,
  Equity = 2,
  Income = 3,
  Expense = 4,
}

export enum NormalBalance {
  Debit = 0,
  Credit = 1,
}

export interface ChartOfAccount {
  id: string;
  code: string;
  name: string;
  accountType: ChartAccountType;
  normalBalance: NormalBalance;
  parentAccountId: string | null;
  parentAccountName: string | null;
  allowDirectPosting: boolean;
  isActive: boolean;
}

export interface CreateChartOfAccountPayload {
  code: string;
  name: string;
  accountType: ChartAccountType;
  normalBalance: NormalBalance;
  parentAccountId: string | null;
  allowDirectPosting: boolean;
}

export interface UpdateChartOfAccountPayload {
  name: string;
  accountType: ChartAccountType;
  normalBalance: NormalBalance;
  parentAccountId: string | null;
  allowDirectPosting: boolean;
  isActive: boolean;
}

@Injectable({ providedIn: 'root' })
export class ChartOfAccountsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/accounting/chart-of-accounts';

  list(): Observable<ChartOfAccount[]> {
    return this.http.get<ChartOfAccount[]>(this.baseUrl);
  }

  create(payload: CreateChartOfAccountPayload): Observable<ChartOfAccount> {
    return this.http.post<ChartOfAccount>(this.baseUrl, payload);
  }

  update(id: string, payload: UpdateChartOfAccountPayload): Observable<ChartOfAccount> {
    return this.http.put<ChartOfAccount>(`${this.baseUrl}/${id}`, payload);
  }
}
