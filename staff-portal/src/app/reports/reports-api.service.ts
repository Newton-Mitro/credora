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

export interface LoanArrearsBucket {
  label: string;
  accountCount: number;
  amount: string;
}

export interface LoanPortfolioReport {
  branchId: string | null;
  branchCode: string | null;
  branchName: string;
  asOfDate: string;
  activeAccountCount: number;
  closedAccountCount: number;
  overdueAccountCount: number;
  disbursedPrincipal: string;
  principalOutstanding: string;
  accruedInterest: string;
  outstandingCharges: string;
  totalOutstanding: string;
  confirmedCollections: string;
  overduePrincipal: string;
  overdueInterest: string;
  overdueCharges: string;
  ledgerReceivableBalance: string;
  ledgerReconciled: boolean;
  arrearsBuckets: LoanArrearsBucket[];
}

export interface LoanArrearsTrendBucket {
  label: string;
  accountCount: number;
  amount: string;
}

export interface LoanArrearsTrendPoint {
  snapshotDate: string;
  accountCount: number;
  principalOverdue: string;
  interestOverdue: string;
  chargesOverdue: string;
  totalOverdue: string;
  buckets: LoanArrearsTrendBucket[];
}

export interface LoanArrearsTrend {
  branchId: string | null;
  branchCode: string | null;
  branchName: string;
  fromDate: string;
  toDate: string;
  points: LoanArrearsTrendPoint[];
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

  getLoanPortfolio(
    branchId = '',
    includeAllBranches = false,
    asOfDate = '',
  ): Observable<LoanPortfolioReport> {
    let params = new HttpParams();
    if (includeAllBranches) params = params.set('includeAllBranches', true);
    if (branchId) params = params.set('branchId', branchId);
    if (asOfDate) params = params.set('asOfDate', asOfDate);
    return this.http.get<LoanPortfolioReport>('/api/v1/reports/loans', { params });
  }

  getLoanArrearsTrend(
    branchId = '',
    includeAllBranches = false,
    fromDate = '',
    toDate = '',
  ): Observable<LoanArrearsTrend> {
    let params = new HttpParams();
    if (includeAllBranches) params = params.set('includeAllBranches', true);
    if (branchId) params = params.set('branchId', branchId);
    if (fromDate) params = params.set('fromDate', fromDate);
    if (toDate) params = params.set('toDate', toDate);
    return this.http.get<LoanArrearsTrend>('/api/v1/reports/loans/arrears-trend', { params });
  }

  exportLoanArrearsTrend(
    branchId = '',
    includeAllBranches = false,
    fromDate = '',
    toDate = '',
  ): Observable<HttpResponse<Blob>> {
    let params = new HttpParams();
    if (includeAllBranches) params = params.set('includeAllBranches', true);
    if (branchId) params = params.set('branchId', branchId);
    if (fromDate) params = params.set('fromDate', fromDate);
    if (toDate) params = params.set('toDate', toDate);
    return this.http.get('/api/v1/reports/exports/loan-arrears-trend.csv', {
      params,
      observe: 'response',
      responseType: 'blob',
    });
  }

  exportLoanPortfolio(
    branchId = '',
    includeAllBranches = false,
    asOfDate = '',
  ): Observable<HttpResponse<Blob>> {
    let params = new HttpParams();
    if (includeAllBranches) params = params.set('includeAllBranches', true);
    if (branchId) params = params.set('branchId', branchId);
    if (asOfDate) params = params.set('asOfDate', asOfDate);
    return this.http.get('/api/v1/reports/exports/loan-portfolio.csv', {
      params,
      observe: 'response',
      responseType: 'blob',
    });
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
