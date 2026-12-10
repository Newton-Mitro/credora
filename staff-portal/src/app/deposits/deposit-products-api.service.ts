import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export enum DepositProductType {
  Savings = 0,
  SpecialDeposit = 1,
  FixedDeposit = 2,
  RecurringDeposit = 3,
  MonthlySavings = 4,
  DoubleDeposit = 5,
}

export enum DepositInterestCalculationMethod {
  Simple = 0,
  Compound = 1,
}

export enum DepositInterestCreditFrequency {
  Monthly = 0,
  Quarterly = 1,
  Annually = 2,
  AtMaturity = 3,
}

export enum DepositMaturityInstruction {
  Payout = 0,
  RenewPrincipal = 1,
  RenewPrincipalAndInterest = 2,
}

export interface DepositProduct {
  id: string;
  code: string;
  name: string;
  type: DepositProductType;
  currencyCode: string;
  depositLiabilityAccountId: string | null;
  isActive: boolean;
  annualInterestRatePercent: number | null;
  interestCalculationMethod: DepositInterestCalculationMethod | null;
  interestCreditFrequency: DepositInterestCreditFrequency | null;
  minimumBalance: number | null;
  maximumBalance: number | null;
  minimumTermMonths: number | null;
  maximumTermMonths: number | null;
  maturityInstruction: DepositMaturityInstruction | null;
  allowEarlyWithdrawal: boolean | null;
  earlyWithdrawalPenaltyPercent: number | null;
  createdAt: string;
}

export interface DepositProductPolicyVersion {
  id: string;
  depositProductId: string;
  type: DepositProductType;
  annualInterestRatePercent: number | null;
  interestCalculationMethod: DepositInterestCalculationMethod | null;
  interestCreditFrequency: DepositInterestCreditFrequency | null;
  minimumBalance: number | null;
  maximumBalance: number | null;
  minimumTermMonths: number | null;
  maximumTermMonths: number | null;
  maturityInstruction: DepositMaturityInstruction | null;
  allowEarlyWithdrawal: boolean | null;
  earlyWithdrawalPenaltyPercent: number | null;
  effectiveFrom: string;
  effectiveTo: string | null;
  createdAt: string;
  createdById: string | null;
}

export interface DepositProductPayload {
  name: string;
  type: DepositProductType;
  annualInterestRatePercent: number | null;
  interestCalculationMethod: DepositInterestCalculationMethod | null;
  interestCreditFrequency: DepositInterestCreditFrequency | null;
  minimumBalance: number | null;
  maximumBalance: number | null;
  minimumTermMonths: number | null;
  maximumTermMonths: number | null;
  maturityInstruction: DepositMaturityInstruction | null;
  allowEarlyWithdrawal: boolean | null;
  earlyWithdrawalPenaltyPercent: number | null;
  policyEffectiveFrom: string | null;
  depositLiabilityAccountId: string | null;
}

export interface CreateDepositProductPayload extends DepositProductPayload {
  code: string;
}

@Injectable({ providedIn: 'root' })
export class DepositProductsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/deposit-products';

  list(): Observable<DepositProduct[]> {
    return this.http.get<DepositProduct[]>(this.baseUrl);
  }

  listPage(page: number, pageSize: number): Observable<PagedResult<DepositProduct>> {
    return this.http.get<PagedResult<DepositProduct>>(`${this.baseUrl}/paged`, {
      params: { page, pageSize },
    });
  }

  getById(id: string): Observable<DepositProduct> {
    return this.http.get<DepositProduct>(`${this.baseUrl}/${id}`);
  }

  getPolicyHistory(id: string): Observable<DepositProductPolicyVersion[]> {
    return this.http.get<DepositProductPolicyVersion[]>(`${this.baseUrl}/${id}/policy-history`);
  }

  create(payload: CreateDepositProductPayload): Observable<DepositProduct> {
    return this.http.post<DepositProduct>(this.baseUrl, payload);
  }

  update(id: string, payload: DepositProductPayload): Observable<DepositProduct> {
    return this.http.put<DepositProduct>(`${this.baseUrl}/${id}`, payload);
  }

  setActive(id: string, isActive: boolean): Observable<DepositProduct> {
    return this.http.patch<DepositProduct>(`${this.baseUrl}/${id}/active`, { isActive });
  }
}
