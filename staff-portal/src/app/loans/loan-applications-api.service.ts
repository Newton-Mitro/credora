import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export enum LoanApplicationStatus {
  Draft = 0,
  Submitted = 1,
  Eligible = 2,
  Ineligible = 3,
  MoreInformationRequired = 4,
  Approved = 5,
  Declined = 6,
  Sanctioned = 7,
  DisbursementRecorded = 8,
  RepaymentScheduleRecorded = 9,
  RepaymentRecorded = 10,
}

export enum LoanEligibilityDecision {
  Eligible = 0,
  NotEligible = 1,
  MoreInformationRequired = 2,
}

export interface LoanEligibilityAssessment {
  id: string;
  decision: LoanEligibilityDecision;
  reviewerUserId: string;
  assessedAt: string;
  notes: string;
}

export enum LoanApprovalDecision {
  Approved = 0,
  Declined = 1,
}

export interface LoanApplicationApproval {
  id: string;
  decision: LoanApprovalDecision;
  approverUserId: string;
  decidedAt: string;
  notes: string;
}

export interface LoanApplicationGuarantor {
  id: string;
  guarantorCustomerId: string;
  relationship: string;
  notes: string | null;
  recordedByUserId: string | null;
  createdAt: string;
}

export interface LoanApplicationCollateral {
  id: string;
  ownerCustomerId: string | null;
  type: string;
  description: string;
  notes: string | null;
  recordedByUserId: string | null;
  createdAt: string;
}

export interface LoanApplicationSanction {
  id: string;
  sanctionedAmount: number;
  currencyCode: string;
  sanctionedByUserId: string;
  sanctionedAt: string;
  notes: string;
}

export interface LoanApplicationDisbursementRecord {
  id: string;
  amount: number;
  currencyCode: string;
  recordedByUserId: string;
  recordedAt: string;
  notes: string;
}

export interface LoanApplicationRepaymentInstallment {
  id: string;
  installmentNumber: number;
  dueDate: string;
  principalAmount: number;
  repaymentEntries: LoanApplicationRepaymentEntry[];
}

export interface LoanApplicationRepaymentEntry {
  id: string;
  idempotencyKey: string;
  amount: number;
  paymentDate: string;
  recordedByUserId: string;
  recordedAt: string;
  notes: string;
  receiptConfirmation: LoanApplicationRepaymentReceiptConfirmation | null;
}

export interface LoanApplicationRepaymentReceiptConfirmation {
  id: string;
  confirmedByUserId: string;
  confirmedAt: string;
  evidenceNotes: string;
}

export interface LoanApplicationRepaymentSchedule {
  id: string;
  totalPrincipal: number;
  currencyCode: string;
  recordedByUserId: string;
  recordedAt: string;
  notes: string;
  installments: LoanApplicationRepaymentInstallment[];
}

export interface LoanApplicationRestructuringRequest {
  id: string;
  idempotencyKey: string;
  requestNotes: string;
  requestedByUserId: string;
  requestedAt: string;
  assessment: LoanApplicationRestructuringAssessment | null;
}

export interface LoanApplicationRestructuringAssessment {
  id: string;
  assessmentNotes: string;
  assessedByUserId: string;
  assessedAt: string;
}

export interface LoanApplication {
  id: string;
  branchId: string | null;
  customerId: string;
  loanProductId: string;
  loanProductPolicyVersionId: string | null;
  applicationNumber: string;
  requestedAmount: number;
  currencyCode: string;
  purpose: string | null;
  status: LoanApplicationStatus;
  submittedAt: string | null;
  submittedByUserId: string | null;
  revision: number;
  eligibilityAssessments: LoanEligibilityAssessment[];
  approvalHistory: LoanApplicationApproval[];
  guarantors: LoanApplicationGuarantor[];
  collateral: LoanApplicationCollateral[];
  sanction: LoanApplicationSanction | null;
  disbursementRecord: LoanApplicationDisbursementRecord | null;
  repaymentSchedule: LoanApplicationRepaymentSchedule | null;
  restructuringRequests: LoanApplicationRestructuringRequest[];
  createdAt: string;
}

export interface LoanApplicationPayload {
  branchId: string | null;
  customerId: string;
  loanProductId: string;
  requestedAmount: number;
  purpose: string | null;
}

export interface LoanApplicationGuarantorPayload {
  guarantorCustomerId: string;
  relationship: string;
  notes: string | null;
}

export interface LoanApplicationCollateralPayload {
  ownerCustomerId: string | null;
  type: string;
  description: string;
  notes: string | null;
}

export interface LoanApplicationSanctionPayload {
  sanctionedAmount: number;
  notes: string;
}

export interface LoanApplicationDisbursementRecordPayload {
  amount: number;
  notes: string;
}

export interface LoanApplicationRepaymentSchedulePayload {
  installments: {
    dueDate: string;
    principalAmount: number;
  }[];
  notes: string;
}

export interface LoanApplicationRepaymentEntryPayload {
  installmentId: string;
  idempotencyKey: string;
  amount: number;
  paymentDate: string;
  notes: string;
}

export interface LoanApplicationRepaymentReceiptConfirmationPayload {
  evidenceNotes: string;
}

export interface LoanApplicationRestructuringRequestPayload {
  idempotencyKey: string;
  requestNotes: string;
}

export interface LoanApplicationRestructuringAssessmentPayload {
  assessmentNotes: string;
}

@Injectable({ providedIn: 'root' })
export class LoanApplicationsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/loan-applications';

  list(): Observable<LoanApplication[]> {
    return this.http.get<LoanApplication[]>(this.baseUrl);
  }

  listPage(page: number, pageSize: number): Observable<PagedResult<LoanApplication>> {
    return this.http.get<PagedResult<LoanApplication>>(`${this.baseUrl}/paged`, {
      params: { page, pageSize },
    });
  }

  getById(id: string): Observable<LoanApplication> {
    return this.http.get<LoanApplication>(`${this.baseUrl}/${id}`);
  }

  create(payload: LoanApplicationPayload): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(this.baseUrl, payload);
  }

  update(id: string, payload: LoanApplicationPayload): Observable<LoanApplication> {
    return this.http.put<LoanApplication>(`${this.baseUrl}/${id}`, payload);
  }

  assessEligibility(
    id: string,
    decision: LoanEligibilityDecision,
    notes: string,
  ): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(`${this.baseUrl}/${id}/eligibility-assessments`, {
      decision,
      notes,
    });
  }

  recordApprovalDecision(
    id: string,
    decision: LoanApprovalDecision,
    notes: string,
  ): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(`${this.baseUrl}/${id}/approval-decisions`, {
      decision,
      notes,
    });
  }

  addGuarantor(id: string, payload: LoanApplicationGuarantorPayload): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(`${this.baseUrl}/${id}/guarantors`, payload);
  }

  addCollateral(id: string, payload: LoanApplicationCollateralPayload): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(`${this.baseUrl}/${id}/collateral`, payload);
  }

  recordSanction(id: string, payload: LoanApplicationSanctionPayload): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(`${this.baseUrl}/${id}/sanctions`, payload);
  }

  recordDisbursement(
    id: string,
    payload: LoanApplicationDisbursementRecordPayload,
  ): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(`${this.baseUrl}/${id}/disbursement-records`, payload);
  }

  recordRepaymentSchedule(
    id: string,
    payload: LoanApplicationRepaymentSchedulePayload,
  ): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(`${this.baseUrl}/${id}/repayment-schedules`, payload);
  }

  recordRepayment(
    id: string,
    payload: LoanApplicationRepaymentEntryPayload,
  ): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(`${this.baseUrl}/${id}/repayment-entries`, payload);
  }

  confirmRepaymentReceipt(
    id: string,
    entryId: string,
    payload: LoanApplicationRepaymentReceiptConfirmationPayload,
  ): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(
      `${this.baseUrl}/${id}/repayment-entries/${entryId}/confirm-receipt`,
      payload,
    );
  }

  recordRestructuringRequest(
    id: string,
    payload: LoanApplicationRestructuringRequestPayload,
  ): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(`${this.baseUrl}/${id}/restructuring-requests`, payload);
  }

  assessRestructuringRequest(
    id: string,
    requestId: string,
    payload: LoanApplicationRestructuringAssessmentPayload,
  ): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(
      `${this.baseUrl}/${id}/restructuring-requests/${requestId}/assessments`,
      payload,
    );
  }

  submit(id: string): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(`${this.baseUrl}/${id}/submit`, {});
  }
}
