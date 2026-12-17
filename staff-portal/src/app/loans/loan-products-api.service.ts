import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export enum LoanProductType {
  GeneralLoan = 0,
  PersonalLoan = 1,
  SmeLoan = 2,
  EducationLoan = 3,
  EmergencyLoan = 4,
  BusinessLoan = 5,
}

export enum LoanInterestCalculationMethod {
  Flat = 0,
  ReducingBalance = 1,
}

export enum LoanRepaymentFrequency {
  Weekly = 0,
  Fortnightly = 1,
  Monthly = 2,
}

export interface LoanProduct {
  id: string;
  code: string;
  name: string;
  type: LoanProductType;
  currencyCode: string;
  loanReceivableAccountId: string | null;
  interestIncomeAccountId: string | null;
  processingFeeIncomeAccountId: string | null;
  lateFeeIncomeAccountId: string | null;
  writeOffExpenseAccountId: string | null;
  isActive: boolean;
  annualRatePercent: number | null;
  interestCalculationMethod: LoanInterestCalculationMethod | null;
  minimumTermMonths: number | null;
  maximumTermMonths: number | null;
  repaymentFrequency: LoanRepaymentFrequency | null;
  gracePeriodDays: number | null;
  processingFeePercent: number | null;
  lateFeePercent: number | null;
  requiresGuarantor: boolean | null;
  requiresCollateral: boolean | null;
  createdAt: string;
}

export interface LoanProductPolicyVersion {
  id: string;
  loanProductId: string;
  annualRatePercent: number | null;
  interestCalculationMethod: LoanInterestCalculationMethod | null;
  minimumTermMonths: number | null;
  maximumTermMonths: number | null;
  repaymentFrequency: LoanRepaymentFrequency | null;
  gracePeriodDays: number | null;
  processingFeePercent: number | null;
  lateFeePercent: number | null;
  requiresGuarantor: boolean | null;
  requiresCollateral: boolean | null;
  effectiveFrom: string;
  effectiveTo: string | null;
  createdAt: string;
  createdById: string | null;
}

export interface LoanProductPayload {
  name: string;
  type: LoanProductType;
  loanReceivableAccountId: string | null;
  interestIncomeAccountId: string | null;
  processingFeeIncomeAccountId: string | null;
  lateFeeIncomeAccountId: string | null;
  writeOffExpenseAccountId: string | null;
  annualRatePercent: number | null;
  interestCalculationMethod: LoanInterestCalculationMethod | null;
  minimumTermMonths: number | null;
  maximumTermMonths: number | null;
  repaymentFrequency: LoanRepaymentFrequency | null;
  gracePeriodDays: number | null;
  processingFeePercent: number | null;
  lateFeePercent: number | null;
  requiresGuarantor: boolean | null;
  requiresCollateral: boolean | null;
  policyEffectiveFrom: string | null;
}

export interface CreateLoanProductPayload extends LoanProductPayload {
  code: string;
}

@Injectable({ providedIn: 'root' })
export class LoanProductsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/loan-products';

  list(): Observable<LoanProduct[]> {
    return this.http.get<LoanProduct[]>(this.baseUrl);
  }

  listPage(page: number, pageSize: number): Observable<PagedResult<LoanProduct>> {
    return this.http.get<PagedResult<LoanProduct>>(`${this.baseUrl}/paged`, {
      params: { page, pageSize },
    });
  }

  getById(id: string): Observable<LoanProduct> {
    return this.http.get<LoanProduct>(`${this.baseUrl}/${id}`);
  }

  getPolicyHistory(id: string): Observable<LoanProductPolicyVersion[]> {
    return this.http.get<LoanProductPolicyVersion[]>(`${this.baseUrl}/${id}/policy-history`);
  }

  create(payload: CreateLoanProductPayload): Observable<LoanProduct> {
    return this.http.post<LoanProduct>(this.baseUrl, payload);
  }

  update(id: string, payload: LoanProductPayload): Observable<LoanProduct> {
    return this.http.put<LoanProduct>(`${this.baseUrl}/${id}`, payload);
  }

  setActive(id: string, isActive: boolean): Observable<LoanProduct> {
    return this.http.patch<LoanProduct>(`${this.baseUrl}/${id}/active`, { isActive });
  }
}
