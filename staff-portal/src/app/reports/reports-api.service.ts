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

export interface BranchReportOption {
  id: string;
  code: string;
  name: string;
}

export interface BranchReportSummary {
  branchId: string | null;
  branchCode: string | null;
  branchName: string;
  businessDayCount: number;
  openBusinessDayCount: number;
  tellerSessionCount: number;
  openTellerSessionCount: number;
  cashTransactionCount: number;
  pendingCashTransactionCount: number;
  postedCashTransactionCount: number;
  rejectedCashTransactionCount: number;
  postedDepositAmount: string;
  postedWithdrawalAmount: string;
  cashTransferCount: number;
  pendingCashTransferCount: number;
  acceptedCashTransferCount: number;
  cancelledCashTransferCount: number;
  acceptedCashTransferAmount: string;
}

@Injectable({ providedIn: 'root' })
export class ReportsApiService {
  private readonly http = inject(HttpClient);

  getOrganizationSummary(
    branchId = '',
    includeAllBranches = false,
  ): Observable<OrganizationReportSummary> {
    let params = new HttpParams();
    if (includeAllBranches) params = params.set('includeAllBranches', true);
    if (branchId) params = params.set('branchId', branchId);
    return this.http.get<OrganizationReportSummary>('/api/v1/reports/dashboard', { params });
  }

  listBranches(): Observable<BranchReportOption[]> {
    return this.http.get<BranchReportOption[]>('/api/v1/reports/branches');
  }

  getBranchSummary(branchId: string): Observable<BranchReportSummary> {
    return this.http.get<BranchReportSummary>(`/api/v1/reports/branches/${branchId}`);
  }

  getAllBranchesSummary(): Observable<BranchReportSummary> {
    return this.http.get<BranchReportSummary>('/api/v1/reports/branches/summary');
  }

  exportTrialBalance(
    fromDate: string,
    toDate: string,
    branchId = '',
    includeAllBranches = false,
  ): Observable<HttpResponse<Blob>> {
    let params = new HttpParams();
    if (includeAllBranches) params = params.set('includeAllBranches', true);
    if (fromDate) params = params.set('fromDate', fromDate);
    if (toDate) params = params.set('toDate', toDate);
    if (branchId) params = params.set('branchId', branchId);
    return this.http.get('/api/v1/reports/exports/trial-balance.csv', {
      params,
      observe: 'response',
      responseType: 'blob',
    });
  }
}
