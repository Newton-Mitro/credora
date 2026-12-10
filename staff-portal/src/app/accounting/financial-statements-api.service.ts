import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export interface FinancialStatementAccountLine {
  accountId: string;
  accountCode: string;
  accountName: string;
  amount: string;
}

export interface IncomeStatement {
  income: FinancialStatementAccountLine[];
  expenses: FinancialStatementAccountLine[];
  totalIncome: string;
  totalExpenses: string;
  netIncome: string;
}

export interface BalanceSheet {
  assets: FinancialStatementAccountLine[];
  liabilities: FinancialStatementAccountLine[];
  equity: FinancialStatementAccountLine[];
  totalAssets: string;
  totalLiabilities: string;
  totalEquity: string;
  currentPeriodNetIncome: string;
  isBalanced: boolean;
}

export interface FinancialStatements {
  incomeStatement: IncomeStatement;
  balanceSheet: BalanceSheet;
}

@Injectable({ providedIn: 'root' })
export class FinancialStatementsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/accounting/financial-statements';

  get(fromDate: string, toDate: string): Observable<FinancialStatements> {
    const params: Record<string, string> = {};
    if (fromDate) params['fromDate'] = fromDate;
    if (toDate) params['toDate'] = toDate;
    return this.http.get<FinancialStatements>(this.baseUrl, { params });
  }
}
