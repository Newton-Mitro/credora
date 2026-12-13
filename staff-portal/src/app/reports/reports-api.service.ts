import { HttpClient, HttpParams, HttpResponse } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export interface OrganizationReportSummary {
  branchCount: number;
  customerCount: number;
  activeMemberCount: number;
  depositAccountCount: number;
  loanApplicationCount: number;
  employeeCount: number;
  pendingPayrollRunCount: number;
  postedLedgerDebits: string;
  postedLedgerCredits: string;
  ledgerBalanced: boolean;
}

@Injectable({ providedIn: 'root' })
export class ReportsApiService {
  private readonly http = inject(HttpClient);

  getOrganizationSummary(): Observable<OrganizationReportSummary> {
    return this.http.get<OrganizationReportSummary>('/api/v1/reports/dashboard');
  }

  exportTrialBalance(fromDate: string, toDate: string): Observable<HttpResponse<Blob>> {
    let params = new HttpParams();
    if (fromDate) params = params.set('fromDate', fromDate);
    if (toDate) params = params.set('toDate', toDate);
    return this.http.get('/api/v1/reports/exports/trial-balance.csv', {
      params,
      observe: 'response',
      responseType: 'blob',
    });
  }
}
