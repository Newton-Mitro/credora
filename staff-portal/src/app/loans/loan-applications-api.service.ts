import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';
import type { LoanProductPolicyVersion } from './loan-products-api.service';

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

export enum LoanDisbursementChannel {
  TellerCash = 0,
  BankTransfer = 1,
}

export enum LoanDisbursementRequestStatus {
  Pending = 0,
  Posted = 1,
  Rejected = 2,
}

export enum LoanRepaymentChannel {
  TellerCash = 0,
  BankTransfer = 1,
}

export enum LoanAccountStatus {
  Active = 0,
  Closed = 1,
}

export enum LoanAccountLifecycleActionType {
  Recovery = 0,
  Payoff = 1,
  Settlement = 2,
  WriteOff = 3,
}

export enum LoanAccountLifecycleActionStatus {
  Pending = 0,
  Approved = 1,
  Rejected = 2,
}

export enum LoanAccountSubledgerEntryType {
  Disbursement = 0,
  PrincipalRepayment = 1,
  InterestAccrual = 2,
  ChargeAssessment = 3,
  Reversal = 4,
}

export enum LoanApplicationCollateralSource {
  Other = 0,
  ShareAccount = 1,
  DepositAccount = 2,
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
  source: LoanApplicationCollateralSource;
  shareAccountId: string | null;
  depositAccountId: string | null;
  pledgedAmount: number | null;
  pledgedCurrencyCode: string | null;
  releasedAt: string | null;
  releasedByUserId: string | null;
  releaseNotes: string | null;
}

export interface LoanCollateralAccountOption {
  id: string;
  accountReference: string;
  productName: string;
  currencyCode: string;
  currentValue: number;
  alreadyPledgedAmount: number;
  availableAmount: number;
}

export interface LoanApplicationCollateralOptions {
  shareAccounts: LoanCollateralAccountOption[];
  depositAccounts: LoanCollateralAccountOption[];
}

export interface LoanApplicationSanction {
  id: string;
  sanctionedAmount: number;
  termMonths: number | null;
  currencyCode: string;
  sanctionedByUserId: string;
  sanctionedAt: string;
  notes: string;
}

export interface LoanApplicationDisbursementRecord {
  id: string;
  amount: number;
  currencyCode: string;
  disbursementRequestId: string | null;
  channel: LoanDisbursementChannel | null;
  loanReceivableAccountId: string | null;
  fundingAccountId: string | null;
  tellerSessionId: string | null;
  bankTransferReference: string | null;
  transactionDate: string | null;
  recordedByUserId: string;
  recordedAt: string;
  approvedByUserId: string | null;
  approvedAt: string | null;
  journalPostingId: string | null;
  notes: string;
}

export interface LoanApplicationDisbursementRequest {
  id: string;
  idempotencyKey: string;
  amount: number;
  currencyCode: string;
  channel: LoanDisbursementChannel;
  loanReceivableAccountId: string;
  fundingAccountId: string;
  tellerSessionId: string | null;
  bankTransferReference: string | null;
  bankTransferDate: string | null;
  notes: string;
  requestedByUserId: string;
  requestedAt: string;
  status: LoanDisbursementRequestStatus;
  resolvedAt: string | null;
  resolvedByUserId: string | null;
  rejectionReason: string | null;
  journalPostingId: string | null;
}

export interface LoanAccountLifecycleAction {
  id: string;
  type: LoanAccountLifecycleActionType;
  amount: number;
  effectiveDate: string;
  fundingAccountId: string | null;
  status: LoanAccountLifecycleActionStatus;
  notes: string;
  requestedByUserId: string;
  requestedAt: string;
  approvedByUserId: string | null;
  approvedAt: string | null;
  approvalNotes: string | null;
  rejectedByUserId: string | null;
  rejectedAt: string | null;
  rejectionReason: string | null;
  waivedAmount: number;
  journalPostingId: string | null;
}

export interface LoanAccountSubledgerEntry {
  id: string;
  type: LoanAccountSubledgerEntryType;
  amount: number;
  principalDelta: number;
  interestDelta: number;
  chargesDelta: number;
  currencyCode: string;
  transactionDate: string;
  journalPostingId: string;
  postedByUserId: string;
  postedAt: string;
  notes: string;
}

export interface LoanAccount {
  id: string;
  accountReference: string;
  currencyCode: string;
  disbursedPrincipal: number;
  principalOutstanding: number;
  accruedInterest: number;
  outstandingCharges: number;
  totalOutstanding: number;
  status: LoanAccountStatus;
  loanProductPolicyVersionId: string | null;
  branchId: string | null;
  openedAt: string;
  openedByUserId: string;
  subledgerEntries: LoanAccountSubledgerEntry[];
  writeOffExpenseAccountId: string | null;
  lifecycleActions: LoanAccountLifecycleAction[];
  lateFeeIncomeAccountId: string | null;
}

export interface LoanApplicationDisbursementOptions {
  loanReceivableAccountConfigured: boolean;
  tellerSessions: {
    id: string;
    branchCode: string;
    branchName: string;
    businessDate: string;
    currencyCode: string;
    availableCash: number;
    cashAccountId: string | null;
  }[];
  bankAccounts: {
    id: string;
    code: string;
    name: string;
  }[];
}

export interface LoanApplicationRepaymentInstallment {
  id: string;
  installmentNumber: number;
  dueDate: string;
  principalAmount: number;
  interestAmount: number;
  lateFeeAmount: number;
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
  channel: LoanRepaymentChannel;
  fundingAccountId: string | null;
  tellerSessionId: string | null;
  bankTransferReference: string | null;
  isReversed: boolean;
  reversalJournalPostingId: string | null;
  reversedByUserId: string | null;
  reversedAt: string | null;
  receiptConfirmation: LoanApplicationRepaymentReceiptConfirmation | null;
}

export enum LoanApplicationRepaymentReversalStatus {
  Pending = 0,
  Approved = 1,
  Rejected = 2,
}

export interface LoanApplicationRepaymentReversal {
  id: string;
  repaymentEntryId: string;
  idempotencyKey: string;
  amount: number;
  reversalDate: string;
  reason: string;
  status: LoanApplicationRepaymentReversalStatus;
  requestedByUserId: string;
  requestedAt: string;
  approvedByUserId: string | null;
  approvedAt: string | null;
  approvalNotes: string | null;
  journalPostingId: string | null;
}

export enum LoanChargeReversalStatus {
  Pending = 0,
  Approved = 1,
  Rejected = 2,
}

export interface LoanChargeReversal {
  id: string;
  repaymentInstallmentId: string;
  idempotencyKey: string;
  amount: number;
  reversalDate: string;
  reason: string;
  status: LoanChargeReversalStatus;
  requestedByUserId: string;
  requestedAt: string;
  approvedByUserId: string | null;
  approvedAt: string | null;
  approvalNotes: string | null;
  journalPostingId: string | null;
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
  totalInterest: number;
  termMonths: number | null;
  gracePeriodDays: number;
  policyGenerated: boolean;
  lateFeePercent: number | null;
  installments: LoanApplicationRepaymentInstallment[];
}

export interface LoanApplicationRestructuringRequest {
  id: string;
  idempotencyKey: string;
  requestNotes: string;
  requestedByUserId: string;
  requestedAt: string;
  assessment: LoanApplicationRestructuringAssessment | null;
  status: LoanApplicationRestructuringStatus;
  replacementPrincipalAmount: number | null;
  replacementTermMonths: number | null;
  effectiveDate: string | null;
  approvedByUserId: string | null;
  approvedAt: string | null;
  approvalNotes: string | null;
}

export enum LoanApplicationRestructuringStatus {
  Pending = 0,
  Approved = 1,
  Declined = 2,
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
  disbursementRequests: LoanApplicationDisbursementRequest[];
  disbursementRecord: LoanApplicationDisbursementRecord | null;
  loanAccount: LoanAccount | null;
  effectivePolicy: LoanProductPolicyVersion | null;
  repaymentSchedule: LoanApplicationRepaymentSchedule | null;
  restructuringRequests: LoanApplicationRestructuringRequest[];
  repaymentReversals: LoanApplicationRepaymentReversal[];
  chargeReversals: LoanChargeReversal[];
  userDisplayNames?: Record<string, string>;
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
  source: LoanApplicationCollateralSource;
  shareAccountId: string | null;
  depositAccountId: string | null;
  pledgedAmount: number | null;
}

export interface ReleaseLoanApplicationCollateralPayload {
  notes: string;
}

export interface LoanApplicationSanctionPayload {
  sanctionedAmount: number;
  termMonths: number;
  notes: string;
}

export interface LoanApplicationDisbursementRecordPayload {
  amount: number;
  idempotencyKey: string;
  channel: LoanDisbursementChannel;
  tellerSessionId: string | null;
  fundingAccountId: string | null;
  bankTransferReference: string | null;
  bankTransferDate: string | null;
  notes: string;
}

export interface RejectLoanApplicationDisbursementPayload {
  reason: string;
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
  channel: LoanRepaymentChannel;
  fundingAccountId: string | null;
  tellerSessionId: string | null;
  bankTransferReference: string | null;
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

export interface LoanApplicationRestructuringApprovalPayload {
  replacementPrincipalAmount: number;
  replacementTermMonths: number;
  effectiveDate: string;
  approvalNotes: string;
}

export interface LoanApplicationRepaymentReversalPayload {
  repaymentEntryId: string;
  idempotencyKey: string;
  reversalDate: string;
  reason: string;
}

export interface LoanApplicationRepaymentReversalApprovalPayload {
  approvalNotes: string;
}

export interface LoanAccountLifecycleActionPayload {
  type: LoanAccountLifecycleActionType;
  amount: number;
  effectiveDate: string;
  fundingAccountId: string | null;
  idempotencyKey: string;
  notes: string;
}

export interface LoanAccountLifecycleActionApprovalPayload {
  approvalNotes: string;
}

export interface LoanAccountLifecycleActionRejectionPayload {
  rejectionReason: string;
}

@Injectable({ providedIn: 'root' })
export class LoanApplicationsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/loan-applications';

  list(): Observable<LoanApplication[]> {
    return this.http.get<LoanApplication[]>(this.baseUrl);
  }

  listPage(
    page: number,
    pageSize: number,
    customerId?: string,
  ): Observable<PagedResult<LoanApplication>> {
    return this.http.get<PagedResult<LoanApplication>>(`${this.baseUrl}/paged`, {
      params: { page, pageSize, ...(customerId ? { customerId } : {}) },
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

  getCollateralOptions(id: string): Observable<LoanApplicationCollateralOptions> {
    return this.http.get<LoanApplicationCollateralOptions>(`${this.baseUrl}/${id}/collateral-options`);
  }

  releaseCollateral(
    id: string,
    collateralId: string,
    payload: ReleaseLoanApplicationCollateralPayload,
  ): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(
      `${this.baseUrl}/${id}/collateral/${collateralId}/release`,
      payload,
    );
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

  getDisbursementOptions(id: string): Observable<LoanApplicationDisbursementOptions> {
    return this.http.get<LoanApplicationDisbursementOptions>(`${this.baseUrl}/${id}/disbursement-options`);
  }

  approveDisbursementRequest(id: string, requestId: string): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(
      `${this.baseUrl}/${id}/disbursement-requests/${requestId}/approve`,
      {},
    );
  }

  rejectDisbursementRequest(
    id: string,
    requestId: string,
    payload: RejectLoanApplicationDisbursementPayload,
  ): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(
      `${this.baseUrl}/${id}/disbursement-requests/${requestId}/reject`,
      payload,
    );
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

  recordRepaymentReversal(
    id: string,
    payload: LoanApplicationRepaymentReversalPayload,
  ): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(
      `${this.baseUrl}/${id}/repayment-reversals`,
      payload,
    );
  }

  approveRepaymentReversal(
    id: string,
    reversalId: string,
    payload: LoanApplicationRepaymentReversalApprovalPayload,
  ): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(
      `${this.baseUrl}/${id}/repayment-reversals/${reversalId}/approve`,
      payload,
    );
  }

  assessLateFee(id: string, installmentId: string): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(
      `${this.baseUrl}/${id}/repayment-schedules/installments/${installmentId}/assess-late-fee`,
      {},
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

  approveRestructuringRequest(
    id: string,
    requestId: string,
    payload: LoanApplicationRestructuringApprovalPayload,
  ): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(
      `${this.baseUrl}/${id}/restructuring-requests/${requestId}/approve`,
      payload,
    );
  }

  recordLifecycleAction(
    id: string,
    payload: LoanAccountLifecycleActionPayload,
  ): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(
      `${this.baseUrl}/${id}/lifecycle-actions`,
      payload,
    );
  }

  approveLifecycleAction(
    id: string,
    actionId: string,
    payload: LoanAccountLifecycleActionApprovalPayload,
  ): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(
      `${this.baseUrl}/${id}/lifecycle-actions/${actionId}/approve`,
      payload,
    );
  }

  rejectLifecycleAction(
    id: string,
    actionId: string,
    payload: LoanAccountLifecycleActionRejectionPayload,
  ): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(
      `${this.baseUrl}/${id}/lifecycle-actions/${actionId}/reject`,
      payload,
    );
  }

  submit(id: string): Observable<LoanApplication> {
    return this.http.post<LoanApplication>(`${this.baseUrl}/${id}/submit`, {});
  }
}
