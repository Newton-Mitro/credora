import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize, map } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { BranchOptionsService } from '../shared/branch-options.service';
import { CustomerSummary, CustomerType, CustomersApiService } from '../customers/customers-api.service';
import { AppIconComponent } from '../shared/app-icon.component';
import { IdentifierDisplayComponent } from '../shared/identifier-display.component';
import { compactIdentifier } from '../shared/identifier-utils';
import { SelectFieldComponent, SelectFieldOption } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { TextareaFieldComponent } from '../shared/forms/textarea-field.component';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { PaginationComponent } from '../shared/pagination.component';
import {
  LoanApplication,
  LoanApprovalDecision,
  LoanApplicationCollateralOptions,
  LoanApplicationCollateralSource,
  LoanApplicationCollateralPayload,
  LoanCollateralAccountOption,
  LoanApplicationDisbursementRecordPayload,
  LoanAccountStatus,
  LoanAccountSubledgerEntryType,
  LoanDisbursementChannel,
  LoanDisbursementRequestStatus,
  LoanRepaymentChannel,
  LoanApplicationGuarantorPayload,
  LoanApplicationPayload,
  LoanApplicationRepaymentEntryPayload,
  LoanApplicationRepaymentInstallment,
  LoanApplicationRepaymentReceiptConfirmationPayload,
  LoanApplicationRepaymentReversalPayload,
  LoanApplicationRepaymentReversalApprovalPayload,
  LoanApplicationRepaymentReversalStatus,
  LoanApplicationRepaymentSchedulePayload,
  ReleaseLoanApplicationCollateralPayload,
  LoanApplicationRestructuringAssessmentPayload,
  LoanApplicationRestructuringStatus,
  LoanApplicationRestructuringApprovalPayload,
  LoanApplicationRestructuringRequestPayload,
  LoanApplicationSanctionPayload,
  LoanApplicationStatus,
  LoanApplicationsApiService,
  LoanEligibilityDecision,
} from './loan-applications-api.service';
import {
  LoanProduct,
  LoanProductType,
  LoanProductsApiService,
} from './loan-products-api.service';

@Component({
  selector: 'app-loan-applications-page',
  imports: [
    DatePipe,
    FormsModule,
    AppIconComponent,
    IdentifierDisplayComponent,
    RouterLink,
    PaginationComponent,
    SelectFieldComponent,
    TextFieldComponent,
    TextareaFieldComponent,
  ],
  templateUrl: './loan-applications-page.component.html',
})
export class LoanApplicationsPageComponent {
  private readonly auth = inject(AuthService);
  protected readonly branchOptions = inject(BranchOptionsService);
  private readonly api = inject(LoanApplicationsApiService);
  private readonly customersApi = inject(CustomersApiService);
  private readonly productsApi = inject(LoanProductsApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private organizationGeneration = 0;
  private applicationsRequestGeneration = 0;
  protected readonly isIndexPage = this.route.snapshot.routeConfig?.path === 'index';
  protected readonly isDetailPage = this.route.snapshot.data['view'] === 'detail';
  protected readonly isEditPage = this.route.snapshot.routeConfig?.path === ':id/edit';
  protected readonly page = signal(1);
  protected readonly pageSize = DEFAULT_PAGE_SIZE;
  protected readonly totalCount = signal(0);
  protected readonly LoanProductType = LoanProductType;
  protected readonly CustomerType = CustomerType;
  protected readonly LoanApplicationStatus = LoanApplicationStatus;
  protected readonly LoanApplicationCollateralSource = LoanApplicationCollateralSource;
  protected readonly LoanApprovalDecision = LoanApprovalDecision;
  protected readonly LoanDisbursementChannel = LoanDisbursementChannel;
  protected readonly LoanDisbursementRequestStatus = LoanDisbursementRequestStatus;
  protected readonly LoanAccountStatus = LoanAccountStatus;
  protected readonly LoanAccountSubledgerEntryType = LoanAccountSubledgerEntryType;
  protected readonly LoanEligibilityDecision = LoanEligibilityDecision;
  protected readonly productTypes = [
    { value: LoanProductType.GeneralLoan, label: 'General loan' },
    { value: LoanProductType.PersonalLoan, label: 'Personal loan' },
    { value: LoanProductType.SmeLoan, label: 'SME loan' },
    { value: LoanProductType.EducationLoan, label: 'Education loan' },
    { value: LoanProductType.EmergencyLoan, label: 'Emergency loan' },
    { value: LoanProductType.BusinessLoan, label: 'Business loan' },
  ];
  protected readonly eligibilityDecisions = [
    { value: LoanEligibilityDecision.Eligible, label: 'Eligible' },
    { value: LoanEligibilityDecision.NotEligible, label: 'Not eligible' },
    { value: LoanEligibilityDecision.MoreInformationRequired, label: 'More information required' },
  ];
  protected readonly approvalDecisions = [
    { value: LoanApprovalDecision.Approved, label: 'Approve' },
    { value: LoanApprovalDecision.Declined, label: 'Decline' },
  ];
  protected readonly disbursementChannels = [
    { value: LoanDisbursementChannel.TellerCash, label: 'Teller cash' },
    { value: LoanDisbursementChannel.BankTransfer, label: 'Bank transfer' },
  ];
  protected readonly hasActiveOrganization = computed(() => !!this.auth.activeOrganizationId());
  protected readonly canAccess = computed(() =>
    this.canReadApplications() || this.canCreatePermission() ||
      this.canSubmitPermission() || this.canAssessPermission() || this.canApprovePermission() ||
      this.canCaptureSecurityPermission() || this.canSanctionPermission() ||
      this.canRecordDisbursementPermission() || this.canApproveDisbursementPermission() ||
      this.canRecordRepaymentSchedulePermission() ||
      this.canRecordRepaymentPermission() || this.canConfirmRepaymentPermission() ||
      this.canRecordRestructuringRequestPermission() || this.canAssessRestructuringRequestPermission(),
  );
  protected readonly canReadApplications = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-applications.read'),
  );
  protected readonly canCreatePermission = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-applications.create'),
  );
  protected readonly canSubmitPermission = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-applications.submit'),
  );
  protected readonly canAssessPermission = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-applications.assess'),
  );
  protected readonly canApprovePermission = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-applications.approve'),
  );
  protected readonly canCaptureSecurityPermission = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-applications.security-capture'),
  );
  protected readonly canSanctionPermission = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-applications.sanction'),
  );
  protected readonly canRecordDisbursementPermission = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-applications.record-disbursement') ||
      this.auth.hasActiveOrganizationPermission('loan-applications.disbursement-request'),
  );
  protected readonly canApproveDisbursementPermission = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-applications.record-disbursement') ||
      this.auth.hasActiveOrganizationPermission('loan-applications.approve-disbursement'),
  );
  protected readonly canRecordRepaymentSchedulePermission = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-applications.record-repayment-schedule'),
  );
  protected readonly canRecordRepaymentPermission = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-applications.record-repayment'),
  );
  protected readonly canConfirmRepaymentPermission = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-applications.confirm-repayment'),
  );
  protected readonly canReverseRepaymentPermission = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-applications.reverse-repayment') ||
      this.auth.hasActiveOrganizationPermission('loan-applications.repayment-reversal-request'),
  );
  protected readonly canRecordRestructuringRequestPermission = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-applications.record-restructuring-request'),
  );
  protected readonly canAssessRestructuringRequestPermission = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-applications.assess-restructuring-request'),
  );
  protected readonly canApproveRestructuringPermission = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-applications.approve-restructuring'),
  );
  protected readonly canReadCustomers = computed(() =>
    this.auth.hasActiveOrganizationPermission('customers.read'),
  );
  protected readonly canAccessLoanProducts = computed(() =>
    this.auth.hasActiveOrganizationPermission('loan-products.read') ||
      this.auth.hasActiveOrganizationPermission('loan-products.manage'),
  );
  protected readonly canCreateDraft = computed(() =>
    this.canCreatePermission() && this.canReadApplications() &&
      this.canReadCustomers() && this.canAccessLoanProducts(),
  );
  protected readonly canSubmit = computed(() =>
    this.canSubmitPermission() && this.canReadApplications() &&
      this.canReadCustomers() && this.canAccessLoanProducts(),
  );
  protected readonly canAssess = computed(() =>
    this.canAssessPermission() && this.canReadApplications() &&
      this.canReadCustomers() && this.canAccessLoanProducts(),
  );
  protected readonly canApprove = computed(() =>
    this.canApprovePermission() && this.canReadApplications() &&
      this.canReadCustomers() && this.canAccessLoanProducts(),
  );
  protected readonly canCaptureSecurity = computed(() =>
    this.canCaptureSecurityPermission() && this.canReadApplications() &&
      this.canReadCustomers() && this.canAccessLoanProducts(),
  );
  protected readonly canSanction = computed(() =>
    this.canSanctionPermission() && this.canReadApplications() &&
      this.canReadCustomers() && this.canAccessLoanProducts(),
  );
  protected readonly canRecordDisbursement = computed(() =>
    this.canRecordDisbursementPermission() && this.canReadApplications() &&
      this.canReadCustomers() && this.canAccessLoanProducts(),
  );
  protected readonly canApproveDisbursement = computed(() =>
    this.canApproveDisbursementPermission() && this.canReadApplications() &&
      this.canReadCustomers() && this.canAccessLoanProducts(),
  );
  protected readonly canRecordRepaymentSchedule = computed(() =>
    this.canRecordRepaymentSchedulePermission() && this.canReadApplications() &&
      this.canReadCustomers() && this.canAccessLoanProducts(),
  );
  protected readonly canRecordRepayment = computed(() =>
    this.canRecordRepaymentPermission() && this.canReadApplications() &&
      this.canReadCustomers() && this.canAccessLoanProducts(),
  );
  protected readonly canConfirmRepayment = computed(() =>
    this.canConfirmRepaymentPermission() && this.canReadApplications() &&
      this.canReadCustomers() && this.canAccessLoanProducts(),
  );
  protected readonly canReverseRepayment = computed(() =>
    this.canReverseRepaymentPermission() && this.canReadApplications(),
  );
  protected readonly canRecordRestructuringRequest = computed(() =>
    this.canRecordRestructuringRequestPermission() && this.canReadApplications() &&
      this.canReadCustomers() && this.canAccessLoanProducts(),
  );
  protected readonly canAssessRestructuringRequest = computed(() =>
    this.canAssessRestructuringRequestPermission() && this.canReadApplications() &&
      this.canReadCustomers() && this.canAccessLoanProducts(),
  );
  protected readonly canApproveRestructuring = computed(() =>
    this.canApproveRestructuringPermission() && this.canReadApplications() &&
      this.canReadCustomers() && this.canAccessLoanProducts(),
  );
  protected readonly applications = signal<LoanApplication[]>([]);
  protected readonly customers = signal<CustomerSummary[]>([]);
  protected readonly loanProducts = signal<LoanProduct[]>([]);
  protected readonly isLoadingApplications = signal(false);
  protected readonly isLoadingCustomers = signal(false);
  protected readonly isLoadingProducts = signal(false);
  protected readonly isSaving = signal(false);
  protected readonly submittingApplicationId = signal<string | null>(null);
  protected readonly assessingApplicationId = signal<string | null>(null);
  protected readonly reviewingApplicationId = signal<string | null>(null);
  protected readonly decidingApplicationId = signal<string | null>(null);
  protected readonly approvalFormApplicationId = signal<string | null>(null);
  protected readonly securityFormApplicationId = signal<string | null>(null);
  protected readonly securityFormType = signal<'guarantor' | 'collateral' | null>(null);
  protected readonly savingSecurityApplicationId = signal<string | null>(null);
  protected readonly collateralOptions = signal<LoanApplicationCollateralOptions | null>(null);
  protected readonly loadingCollateralOptions = signal(false);
  protected readonly collateralReleaseFormId = signal<string | null>(null);
  protected readonly collateralReleaseNotes = signal('');
  protected readonly releasingCollateralId = signal<string | null>(null);
  protected readonly sanctionFormApplicationId = signal<string | null>(null);
  protected readonly sanctioningApplicationId = signal<string | null>(null);
  protected readonly disbursementFormApplicationId = signal<string | null>(null);
  protected readonly recordingDisbursementApplicationId = signal<string | null>(null);
  protected readonly disbursementOptions = signal<{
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
    bankAccounts: { id: string; code: string; name: string }[];
  } | null>(null);
  protected readonly loadingDisbursementOptions = signal(false);
  protected readonly resolvingDisbursementRequestId = signal<string | null>(null);
  protected readonly disbursementRejectionFormRequestId = signal<string | null>(null);
  protected readonly disbursementRejectionDraft = signal('');
  protected readonly repaymentScheduleFormApplicationId = signal<string | null>(null);
  protected readonly recordingRepaymentScheduleApplicationId = signal<string | null>(null);
  protected readonly repaymentFormApplicationId = signal<string | null>(null);
  protected readonly recordingRepaymentApplicationId = signal<string | null>(null);
  protected readonly receiptConfirmationEntryId = signal<string | null>(null);
  protected readonly confirmingReceiptApplicationId = signal<string | null>(null);
  protected readonly assessingLateFeeApplicationId = signal<string | null>(null);
  protected readonly restructuringRequestFormApplicationId = signal<string | null>(null);
  protected readonly recordingRestructuringRequestApplicationId = signal<string | null>(null);
  protected readonly restructuringAssessmentFormRequestId = signal<string | null>(null);
  protected readonly assessingRestructuringRequestApplicationId = signal<string | null>(null);
  protected readonly restructuringApprovalFormRequestId = signal<string | null>(null);
  protected readonly approvingRestructuringRequestApplicationId = signal<string | null>(null);
  protected readonly editingApplicationId = signal<string | null>(null);
  protected readonly pageError = signal<string | null>(null);
  protected readonly customerError = signal<string | null>(null);
  protected readonly productError = signal<string | null>(null);
  protected readonly actionError = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);
  protected approvalDraft: {
    decision: LoanApprovalDecision | null;
    notes: string;
  } = this.emptyApprovalDraft();
  protected guarantorDraft = this.emptyGuarantorDraft();
  protected collateralDraft = this.emptyCollateralDraft();
  protected sanctionDraft = this.emptySanctionDraft();
  protected disbursementDraft = this.emptyDisbursementDraft();
  protected readonly currentUserId = this.auth.currentUser()?.id ?? null;
  private disbursementOptionsRequestId = 0;
  private collateralOptionsRequestId = 0;
  protected readonly collateralSourceOptions: SelectFieldOption[] = [
    { value: LoanApplicationCollateralSource.Other, label: 'Other property' },
    { value: LoanApplicationCollateralSource.ShareAccount, label: 'Share account' },
    { value: LoanApplicationCollateralSource.DepositAccount, label: 'Deposit account' },
  ];
  protected readonly tellerSessionOptions = computed(() =>
    (this.disbursementOptions()?.tellerSessions ?? []).map((session) => ({
      value: session.id,
      label: `${session.branchName} (${session.branchCode}) · ${session.businessDate} · ${session.availableCash.toFixed(4)} ${session.currencyCode}`,
    })),
  );
  protected readonly bankAccountOptions = computed(() =>
    (this.disbursementOptions()?.bankAccounts ?? []).map((account) => ({
      value: account.id,
      label: `${account.code} — ${account.name}`,
    })),
  );
  protected readonly repaymentChannelOptions: SelectFieldOption[] = [
    { value: LoanRepaymentChannel.TellerCash, label: 'Teller cash' },
    { value: LoanRepaymentChannel.BankTransfer, label: 'Bank transfer' },
  ];
  protected repaymentScheduleDraft = this.emptyRepaymentScheduleDraft();
  protected repaymentDraft = this.emptyRepaymentDraft();
  protected receiptConfirmationDraft: LoanApplicationRepaymentReceiptConfirmationPayload = {
    evidenceNotes: '',
  };
  protected restructuringRequestDraft: LoanApplicationRestructuringRequestPayload =
    this.emptyRestructuringRequestDraft();
  protected restructuringAssessmentDraft: LoanApplicationRestructuringAssessmentPayload =
    this.emptyRestructuringAssessmentDraft();
  protected restructuringApprovalDraft: LoanApplicationRestructuringApprovalPayload =
    this.emptyRestructuringApprovalDraft();
  protected assessmentDraft: {
    decision: LoanEligibilityDecision | null;
    notes: string;
  } = this.emptyAssessmentDraft();
  protected draft: LoanApplicationPayload = this.emptyDraft();
  protected readonly editId = toSignal(
    this.route.paramMap.pipe(map((params) => params.get('id'))),
    { initialValue: this.route.snapshot.paramMap.get('id') },
  );

  constructor() {
    effect(() => {
      const organizationId = this.auth.activeOrganizationId();
      const canReadApplications = this.canReadApplications();
      const canCreateDraft = this.canCreateDraft();
      const canAssess = this.canAssess();
      const canApprove = this.canApprove();
      const canCaptureSecurity = this.canCaptureSecurity();
      const canSanction = this.canSanction();
      const canRecordDisbursement = this.canRecordDisbursement();
      const canApproveDisbursement = this.canApproveDisbursement();
      const canRecordRepaymentSchedule = this.canRecordRepaymentSchedule();
      const canRecordRepayment = this.canRecordRepayment();
      const canConfirmRepayment = this.canConfirmRepayment();
      const canRecordRestructuringRequest = this.canRecordRestructuringRequest();
      const canAssessRestructuringRequest = this.canAssessRestructuringRequest();
      const editId = this.editId();
      const generation = ++this.organizationGeneration;
      this.branchOptions.load();

      this.applications.set([]);
      this.page.set(1);
      this.totalCount.set(0);
      this.customers.set([]);
      this.loanProducts.set([]);
      this.pageError.set(null);
      this.customerError.set(null);
      this.productError.set(null);
      this.actionError.set(null);
      this.successMessage.set(null);
      this.editingApplicationId.set(null);
      this.reviewingApplicationId.set(null);
      this.assessmentDraft = this.emptyAssessmentDraft();
      this.approvalFormApplicationId.set(null);
      this.approvalDraft = this.emptyApprovalDraft();
      this.securityFormApplicationId.set(null);
      this.securityFormType.set(null);
      this.savingSecurityApplicationId.set(null);
      this.guarantorDraft = this.emptyGuarantorDraft();
      this.collateralDraft = this.emptyCollateralDraft();
      this.collateralOptionsRequestId++;
      this.collateralOptions.set(null);
      this.loadingCollateralOptions.set(false);
      this.collateralReleaseFormId.set(null);
      this.collateralReleaseNotes.set('');
      this.releasingCollateralId.set(null);
      this.sanctionFormApplicationId.set(null);
      this.sanctioningApplicationId.set(null);
      this.sanctionDraft = this.emptySanctionDraft();
      this.disbursementFormApplicationId.set(null);
      this.recordingDisbursementApplicationId.set(null);
      this.disbursementDraft = this.emptyDisbursementDraft();
      this.disbursementOptions.set(null);
      this.loadingDisbursementOptions.set(false);
      this.disbursementOptionsRequestId++;
      this.resolvingDisbursementRequestId.set(null);
      this.disbursementRejectionFormRequestId.set(null);
      this.disbursementRejectionDraft.set('');
      this.repaymentScheduleFormApplicationId.set(null);
      this.recordingRepaymentScheduleApplicationId.set(null);
      this.repaymentScheduleDraft = this.emptyRepaymentScheduleDraft();
      this.repaymentFormApplicationId.set(null);
      this.recordingRepaymentApplicationId.set(null);
      this.repaymentDraft = this.emptyRepaymentDraft();
      this.receiptConfirmationEntryId.set(null);
      this.confirmingReceiptApplicationId.set(null);
      this.assessingLateFeeApplicationId.set(null);
      this.receiptConfirmationDraft = { evidenceNotes: '' };
      this.restructuringRequestFormApplicationId.set(null);
      this.recordingRestructuringRequestApplicationId.set(null);
      this.restructuringRequestDraft = this.emptyRestructuringRequestDraft();
      this.restructuringAssessmentFormRequestId.set(null);
      this.assessingRestructuringRequestApplicationId.set(null);
      this.restructuringAssessmentDraft = this.emptyRestructuringAssessmentDraft();
      this.draft = this.emptyDraft();
      this.isLoadingApplications.set(false);
      this.isLoadingCustomers.set(false);
      this.isLoadingProducts.set(false);
      this.isSaving.set(false);
      this.submittingApplicationId.set(null);
      this.assessingApplicationId.set(null);
      this.decidingApplicationId.set(null);

      if (!organizationId) return;
      if (canReadApplications) this.loadApplications(generation, editId, 1);
      if (canCreateDraft || canAssess || canApprove || canCaptureSecurity || canSanction || canRecordDisbursement || canApproveDisbursement || canRecordRepaymentSchedule || canRecordRepayment || canConfirmRepayment || canRecordRestructuringRequest || canAssessRestructuringRequest) {
        this.loadCustomers(generation);
        this.loadLoanProducts(generation);
      }
    });
  }

  protected changePage(page: number): void {
    if (!this.isIndexPage || page === this.page()) return;
    this.page.set(page);
    this.loadApplications(this.organizationGeneration, null, page);
  }

  protected toggleDisbursementForm(application: LoanApplication): void {
    if (!this.canApproveDisbursement() ||
        !this.isDisbursementRecordable(application) ||
        this.recordingDisbursementApplicationId()) return;

    if (this.disbursementFormApplicationId() === application.id) {
      this.closeDisbursementForm();
      return;
    }

    this.disbursementFormApplicationId.set(application.id);
    this.disbursementDraft = {
      amount: application.sanction?.sanctionedAmount ?? null,
      idempotencyKey: crypto.randomUUID(),
      channel: LoanDisbursementChannel.TellerCash,
      tellerSessionId: '',
      fundingAccountId: '',
      bankTransferReference: '',
      bankTransferDate: '',
      notes: '',
    };
    this.disbursementOptions.set(null);
    this.loadDisbursementOptions(application.id);
    this.clearMessages();
  }

  protected recordDisbursement(form: NgForm, application: LoanApplication): void {
    if (form.invalid || !this.canRecordDisbursement() ||
        !this.isDisbursementRecordable(application) ||
        this.recordingDisbursementApplicationId()) {
      form.control.markAllAsTouched();
      return;
    }

    const amount = Number(this.disbursementDraft.amount);
    const amountText = String(amount);
    const sanctionedAmount = application.sanction?.sanctionedAmount;
    if (!Number.isFinite(amount) ||
        amount <= 0 ||
        sanctionedAmount === undefined ||
        amount > sanctionedAmount ||
        (amountText.split('.')[1]?.length ?? 0) > 4) {
      this.actionError.set('Enter a positive amount no greater than the sanctioned amount, with at most four decimal places.');
      return;
    }
    if (!this.disbursementDraft.notes.trim()) {
      this.actionError.set('Disbursement notes are required.');
      return;
    }
    if (this.disbursementDraft.channel === LoanDisbursementChannel.TellerCash &&
        !this.disbursementDraft.tellerSessionId) {
      this.actionError.set('Select one of your open teller sessions with available cash.');
      return;
    }
    if (this.disbursementDraft.channel === LoanDisbursementChannel.BankTransfer &&
        (!this.disbursementDraft.fundingAccountId ||
         !this.disbursementDraft.bankTransferReference.trim() ||
         !this.disbursementDraft.bankTransferDate)) {
      this.actionError.set('Select a bank asset account and provide the transfer reference and date.');
      return;
    }

    const generation = this.organizationGeneration;
    const payload: LoanApplicationDisbursementRecordPayload = {
      amount,
      idempotencyKey: this.disbursementDraft.idempotencyKey,
      channel: this.disbursementDraft.channel,
      tellerSessionId: this.disbursementDraft.channel === LoanDisbursementChannel.TellerCash
        ? this.disbursementDraft.tellerSessionId
        : null,
      fundingAccountId: this.disbursementDraft.channel === LoanDisbursementChannel.BankTransfer
        ? this.disbursementDraft.fundingAccountId
        : null,
      bankTransferReference: this.disbursementDraft.channel === LoanDisbursementChannel.BankTransfer
        ? this.disbursementDraft.bankTransferReference.trim()
        : null,
      bankTransferDate: this.disbursementDraft.channel === LoanDisbursementChannel.BankTransfer
        ? this.disbursementDraft.bankTransferDate
        : null,
      notes: this.disbursementDraft.notes.trim(),
    };
    this.actionError.set(null);
    this.successMessage.set(null);
    this.recordingDisbursementApplicationId.set(application.id);
    this.api.recordDisbursement(application.id, payload).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) {
          this.recordingDisbursementApplicationId.set(null);
        }
      }),
    ).subscribe({
      next: (recorded) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((applications) =>
          applications.map((item) => item.id === recorded.id ? recorded : item));
        this.closeDisbursementForm();
        this.successMessage.set('Payout request recorded. A different authorized staff member must approve it before the ledger is posted.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected approveDisbursementRequest(
    application: LoanApplication,
    requestId: string,
  ): void {
    if (!this.canRecordDisbursement() ||
        this.resolvingDisbursementRequestId() ||
        !application.disbursementRequests.some((request) =>
          request.id === requestId && request.status === LoanDisbursementRequestStatus.Pending)) return;

    const generation = this.organizationGeneration;
    this.actionError.set(null);
    this.successMessage.set(null);
    this.resolvingDisbursementRequestId.set(requestId);
    this.api.approveDisbursementRequest(application.id, requestId).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.resolvingDisbursementRequestId.set(null);
      }),
    ).subscribe({
      next: (updated) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((applications) =>
          applications.map((item) => item.id === updated.id ? updated : item));
        this.successMessage.set('Payout approved and posted to the ledger.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected toggleDisbursementRejectionForm(requestId: string): void {
    if (!this.canApproveDisbursement() || this.resolvingDisbursementRequestId()) return;
    if (this.disbursementRejectionFormRequestId() === requestId) {
      this.disbursementRejectionFormRequestId.set(null);
      this.disbursementRejectionDraft.set('');
      return;
    }
    this.disbursementRejectionFormRequestId.set(requestId);
    this.disbursementRejectionDraft.set('');
    this.clearMessages();
  }

  protected rejectDisbursementRequest(
    form: NgForm,
    application: LoanApplication,
    requestId: string,
  ): void {
    if (form.invalid || !this.canApproveDisbursement() ||
        this.resolvingDisbursementRequestId() ||
        !application.disbursementRequests.some((request) =>
          request.id === requestId && request.status === LoanDisbursementRequestStatus.Pending)) {
      form.control.markAllAsTouched();
      return;
    }
    const reason = this.disbursementRejectionDraft().trim();
    if (!reason) {
      this.actionError.set('A rejection reason is required.');
      return;
    }

    const generation = this.organizationGeneration;
    this.actionError.set(null);
    this.successMessage.set(null);
    this.resolvingDisbursementRequestId.set(requestId);
    this.api.rejectDisbursementRequest(application.id, requestId, { reason }).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.resolvingDisbursementRequestId.set(null);
      }),
    ).subscribe({
      next: (updated) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((applications) =>
          applications.map((item) => item.id === updated.id ? updated : item));
        this.disbursementRejectionFormRequestId.set(null);
        this.disbursementRejectionDraft.set('');
        this.successMessage.set('Payout request rejected. The reserved teller cash is released.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected toggleRepaymentScheduleForm(application: LoanApplication): void {
    if (!this.canRecordRepaymentSchedule() ||
        !this.isRepaymentScheduleRecordable(application) ||
        this.recordingRepaymentScheduleApplicationId()) return;

    if (this.repaymentScheduleFormApplicationId() === application.id) {
      this.closeRepaymentScheduleForm();
      return;
    }

    this.repaymentScheduleFormApplicationId.set(application.id);
    this.repaymentScheduleDraft = {
      installments: [{
        dueDate: '',
        principalAmount: application.disbursementRecord?.amount ?? null,
      }],
      notes: '',
    };
    this.clearMessages();
  }

  protected addScheduleInstallment(): void {
    this.repaymentScheduleDraft.installments.push({ dueDate: '', principalAmount: null });
  }

  protected removeScheduleInstallment(index: number): void {
    if (this.repaymentScheduleDraft.installments.length > 1) {
      this.repaymentScheduleDraft.installments.splice(index, 1);
    }
  }

  protected recordRepaymentSchedule(form: NgForm, application: LoanApplication): void {
    if (form.invalid || !this.canRecordRepaymentSchedule() ||
        !this.isRepaymentScheduleRecordable(application) ||
        this.recordingRepaymentScheduleApplicationId()) {
      form.control.markAllAsTouched();
      return;
    }

    const installments = this.repaymentScheduleDraft.installments.map((installment) => ({
      dueDate: installment.dueDate,
      principalAmount: Number(installment.principalAmount),
    }));
    let totalUnits = 0;
    let previousDueDate = '';
    for (const installment of installments) {
      const amountText = String(installment.principalAmount);
      if (!installment.dueDate ||
          !Number.isFinite(installment.principalAmount) ||
          installment.principalAmount <= 0 ||
          (amountText.split('.')[1]?.length ?? 0) > 4) {
        this.actionError.set('Enter each installment date and a positive principal amount with at most four decimal places.');
        return;
      }
      if (previousDueDate && installment.dueDate <= previousDueDate) {
        this.actionError.set('Installment due dates must be in chronological order and cannot repeat.');
        return;
      }
      totalUnits += Math.round(installment.principalAmount * 10_000);
      previousDueDate = installment.dueDate;
    }

    const recordedAmount = application.disbursementRecord?.amount;
    if (recordedAmount === undefined || totalUnits !== Math.round(recordedAmount * 10_000)) {
      this.actionError.set('Installment principal amounts must total the recorded disbursement amount.');
      return;
    }
    if (!this.repaymentScheduleDraft.notes.trim()) {
      this.actionError.set('Schedule notes are required.');
      return;
    }

    const generation = this.organizationGeneration;
    const payload: LoanApplicationRepaymentSchedulePayload = {
      installments,
      notes: this.repaymentScheduleDraft.notes.trim(),
    };
    this.actionError.set(null);
    this.successMessage.set(null);
    this.recordingRepaymentScheduleApplicationId.set(application.id);
    this.api.recordRepaymentSchedule(application.id, payload).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) {
          this.recordingRepaymentScheduleApplicationId.set(null);
        }
      }),
    ).subscribe({
      next: (recorded) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((applications) =>
          applications.map((item) => item.id === recorded.id ? recorded : item));
        this.closeRepaymentScheduleForm();
        this.successMessage.set('Principal-only repayment schedule recorded. No interest or fees were calculated, and no payments were collected or posted.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected toggleRepaymentForm(application: LoanApplication, installmentId?: string): void {
    if (!this.canRecordRepayment() ||
        !this.isRepayable(application) ||
        this.recordingRepaymentApplicationId()) return;

    if (this.repaymentFormApplicationId() === application.id) {
      this.closeRepaymentForm();
      return;
    }

    const repayableInstallments = this.repayableInstallments(application);
    const firstInstallment = repayableInstallments.find((installment) => installment.id === installmentId) ??
      repayableInstallments[0];
    if (!firstInstallment) return;
    this.repaymentFormApplicationId.set(application.id);
    this.repaymentDraft = {
      installmentId: firstInstallment.id,
      amount: this.outstandingPrincipal(firstInstallment),
      paymentDate: this.localDateToday(),
      notes: '',
      channel: LoanRepaymentChannel.BankTransfer,
      fundingAccountId: null,
      tellerSessionId: null,
      bankTransferReference: '',
      idempotencyKey: crypto.randomUUID(),
    };
    this.disbursementOptions.set(null);
    this.loadDisbursementOptions(application.id);
    this.clearMessages();
  }

  protected selectRepaymentInstallment(installmentId: string, application: LoanApplication): void {
    const installment = this.repayableInstallments(application)
      .find((item) => item.id === installmentId);
    this.repaymentDraft = {
      ...this.repaymentDraft,
      installmentId,
      amount: installment ? this.outstandingPrincipal(installment) : null,
    };
  }

  protected selectRepaymentTellerSession(sessionId: string): void {
    const session = (this.disbursementOptions()?.tellerSessions ?? [])
      .find((item) => item.id === sessionId);
    this.repaymentDraft = {
      ...this.repaymentDraft,
      tellerSessionId: sessionId,
      fundingAccountId: session?.cashAccountId ?? null,
    };
  }

  protected outstandingPrincipal(installment: LoanApplicationRepaymentInstallment): number {
    return Math.max(
      0,
      installment.principalAmount + (installment.interestAmount ?? 0) -
        installment.repaymentEntries.reduce((total, entry) => total + entry.amount, 0),
    );
  }

  protected confirmedRepaymentPrincipal(installment: LoanApplicationRepaymentInstallment): number {
    return installment.repaymentEntries.reduce(
      (total, entry) => total + (entry.receiptConfirmation ? entry.amount : 0),
      0,
    );
  }

  protected remainingConfirmedPrincipal(installment: LoanApplicationRepaymentInstallment): number {
    return Math.max(0, installment.principalAmount - this.confirmedRepaymentPrincipal(installment));
  }

  protected installmentDueStatus(
    installment: LoanApplicationRepaymentInstallment,
    application: LoanApplication,
  ): 'receipt-confirmed' | 'overdue' | 'due-today' | 'upcoming' {
    if (this.remainingConfirmedPrincipal(installment).toFixed(4) === '0.0000') {
      return 'receipt-confirmed';
    }

    const today = this.localDateToday();
    const overdueDate = new Date(`${installment.dueDate}T00:00:00Z`);
    overdueDate.setUTCDate(overdueDate.getUTCDate() + (application.repaymentSchedule?.gracePeriodDays ?? 0) + 1);
    const overdueDateText = overdueDate.toISOString().slice(0, 10);
    if (today >= overdueDateText) return 'overdue';
    if (installment.dueDate === today) return 'due-today';
    return 'upcoming';
  }

  protected repayableInstallments(application: LoanApplication): LoanApplicationRepaymentInstallment[] {
    return (application.repaymentSchedule?.installments ?? [])
      .filter((installment) => this.outstandingPrincipal(installment) > 0);
  }

  protected customerOptions(excludeCustomerId?: string): SelectFieldOption[] {
    return this.customers()
      .filter((customer) => customer.id !== excludeCustomerId)
      .map((customer) => ({
        value: customer.id,
        label: this.customerLabel(customer),
      }));
  }

  protected collateralOwnerOptions(): SelectFieldOption[] {
    return [
      { value: '', label: 'Not specified' },
      ...this.customerOptions(),
    ];
  }

  protected repaymentInstallmentOptions(application: LoanApplication): SelectFieldOption[] {
    return this.repayableInstallments(application).map((installment) => ({
      value: installment.id,
      label: `#${installment.installmentNumber} — ${installment.dueDate} — ${application.repaymentSchedule?.currencyCode} ${this.outstandingPrincipal(installment).toFixed(4)} remaining`,
    }));
  }

  protected selectedInstallmentOutstanding(application: LoanApplication): number {
    const installment = this.repayableInstallments(application)
      .find((item) => item.id === this.repaymentDraft.installmentId);
    return installment ? this.outstandingPrincipal(installment) : 0;
  }

  protected recordRepayment(form: NgForm, application: LoanApplication): void {
    if (form.invalid || !this.canRecordRepayment() ||
        !this.isRepayable(application) ||
        this.recordingRepaymentApplicationId()) {
      form.control.markAllAsTouched();
      return;
    }

    const installment = this.repayableInstallments(application)
      .find((item) => item.id === this.repaymentDraft.installmentId);
    const amount = Number(this.repaymentDraft.amount);
    const amountText = String(amount);
    if (!installment ||
        !Number.isFinite(amount) ||
        amount <= 0 ||
        amount > this.outstandingPrincipal(installment) ||
        (amountText.split('.')[1]?.length ?? 0) > 4) {
      this.actionError.set('Enter a positive amount no greater than the installment remaining principal, with at most four decimal places.');
      return;
    }
    if (!this.repaymentDraft.paymentDate || !this.repaymentDraft.notes.trim()) {
      this.actionError.set('A payment date and repayment notes are required.');
      return;
    }
    if (!this.repaymentDraft.fundingAccountId) {
      this.actionError.set('Select a funding account for this repayment.');
      return;
    }
    if (this.repaymentDraft.channel === LoanRepaymentChannel.TellerCash &&
        !this.repaymentDraft.tellerSessionId) {
      this.actionError.set('Select the receiving teller session.');
      return;
    }
    if (this.repaymentDraft.channel === LoanRepaymentChannel.BankTransfer &&
        !this.repaymentDraft.bankTransferReference.trim()) {
      this.actionError.set('Enter the bank transfer reference.');
      return;
    }

    const generation = this.organizationGeneration;
    const payload: LoanApplicationRepaymentEntryPayload = {
      installmentId: installment.id,
      idempotencyKey: this.repaymentDraft.idempotencyKey,
      amount,
      paymentDate: this.repaymentDraft.paymentDate,
      notes: this.repaymentDraft.notes.trim(),
      channel: this.repaymentDraft.channel,
      fundingAccountId: this.repaymentDraft.fundingAccountId,
      tellerSessionId: this.repaymentDraft.tellerSessionId,
      bankTransferReference: this.repaymentDraft.bankTransferReference.trim() || null,
    };
    this.actionError.set(null);
    this.successMessage.set(null);
    this.recordingRepaymentApplicationId.set(application.id);
    this.api.recordRepayment(application.id, payload).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) {
          this.recordingRepaymentApplicationId.set(null);
        }
      }),
    ).subscribe({
      next: (recorded) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((applications) =>
          applications.map((item) => item.id === recorded.id ? recorded : item));
        this.closeRepaymentForm();
        this.successMessage.set('Repayment entry recorded. Confirm receipt separately to post funds and reduce the loan account.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected toggleReceiptConfirmationForm(
    application: LoanApplication,
    entryId: string,
  ): void {
    if (!this.canConfirmRepayment() ||
        this.confirmingReceiptApplicationId() ||
        !this.hasUnconfirmedRepaymentEntry(application, entryId)) return;

    if (this.receiptConfirmationEntryId() === entryId) {
      this.closeReceiptConfirmationForm();
      return;
    }

    this.receiptConfirmationEntryId.set(entryId);
    this.receiptConfirmationDraft = { evidenceNotes: '' };
    this.clearMessages();
  }

  protected assessLateFee(application: LoanApplication, installment: LoanApplicationRepaymentInstallment): void {
    if (this.assessingLateFeeApplicationId()) return;
    const generation = this.organizationGeneration;
    this.actionError.set(null);
    this.successMessage.set(null);
    this.assessingLateFeeApplicationId.set(application.id);
    this.api.assessLateFee(application.id, installment.id).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) {
          this.assessingLateFeeApplicationId.set(null);
        }
      }),
    ).subscribe({
      next: (updated) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((items) =>
          items.map((item) => item.id === updated.id ? updated : item));
        this.successMessage.set('Late fee assessed and posted.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected confirmRepaymentReceipt(
    form: NgForm,
    application: LoanApplication,
    entryId: string,
  ): void {
    if (form.invalid || !this.canConfirmRepayment() ||
        !this.hasUnconfirmedRepaymentEntry(application, entryId) ||
        this.confirmingReceiptApplicationId()) {
      form.control.markAllAsTouched();
      return;
    }
    if (!this.receiptConfirmationDraft.evidenceNotes.trim()) {
      this.actionError.set('Receipt evidence notes are required.');
      return;
    }

    const generation = this.organizationGeneration;
    const payload: LoanApplicationRepaymentReceiptConfirmationPayload = {
      evidenceNotes: this.receiptConfirmationDraft.evidenceNotes.trim(),
    };
    this.actionError.set(null);
    this.successMessage.set(null);
    this.confirmingReceiptApplicationId.set(application.id);
    this.api.confirmRepaymentReceipt(application.id, entryId, payload).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) {
          this.confirmingReceiptApplicationId.set(null);
        }
      }),
    ).subscribe({
      next: (confirmed) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((applications) =>
          applications.map((item) => item.id === confirmed.id ? confirmed : item));
        this.closeReceiptConfirmationForm();
        this.successMessage.set('Receipt confirmation recorded by a separate staff member. No funds were processed or posted.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected hasUnconfirmedRepaymentEntry(application: LoanApplication, entryId: string): boolean {
    return application.repaymentSchedule?.installments
      .some((installment) => installment.repaymentEntries
        .some((entry) => entry.id === entryId && entry.receiptConfirmation === null)) ?? false;
  }

  protected hasReceiptConfirmationForm(application: LoanApplication): boolean {
    const entryId = this.receiptConfirmationEntryId();
    return !!entryId && (application.repaymentSchedule?.installments
      .some((installment) => installment.repaymentEntries
        .some((entry) => entry.id === entryId)) ?? false);
  }

  protected isRestructuringRequestable(application: LoanApplication): boolean {
    return !!application.repaymentSchedule &&
      (application.status === LoanApplicationStatus.RepaymentScheduleRecorded ||
        application.status === LoanApplicationStatus.RepaymentRecorded);
  }

  protected toggleRestructuringRequestForm(application: LoanApplication): void {
    if (!this.canRecordRestructuringRequest() ||
        !this.isRestructuringRequestable(application) ||
        this.recordingRestructuringRequestApplicationId()) return;

    if (this.restructuringRequestFormApplicationId() === application.id) {
      this.closeRestructuringRequestForm();
      return;
    }

    this.restructuringRequestFormApplicationId.set(application.id);
    this.restructuringRequestDraft = {
      idempotencyKey: crypto.randomUUID(),
      requestNotes: '',
    };
    this.clearMessages();
  }

  protected recordRestructuringRequest(form: NgForm, application: LoanApplication): void {
    if (form.invalid || !this.canRecordRestructuringRequest() ||
        !this.isRestructuringRequestable(application) ||
        this.recordingRestructuringRequestApplicationId()) {
      form.control.markAllAsTouched();
      return;
    }
    if (!this.restructuringRequestDraft.requestNotes.trim()) {
      this.actionError.set('Restructuring request notes are required.');
      return;
    }

    const generation = this.organizationGeneration;
    const payload: LoanApplicationRestructuringRequestPayload = {
      idempotencyKey: this.restructuringRequestDraft.idempotencyKey,
      requestNotes: this.restructuringRequestDraft.requestNotes.trim(),
    };
    this.actionError.set(null);
    this.successMessage.set(null);
    this.recordingRestructuringRequestApplicationId.set(application.id);
    this.api.recordRestructuringRequest(application.id, payload).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) {
          this.recordingRestructuringRequestApplicationId.set(null);
        }
      }),
    ).subscribe({
      next: (recorded) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((applications) =>
          applications.map((item) => item.id === recorded.id ? recorded : item));
        this.closeRestructuringRequestForm();
        this.successMessage.set('Restructuring request recorded for staff assessment only. The schedule, balance, and application status are unchanged.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected toggleRestructuringAssessmentForm(
    application: LoanApplication,
    requestId: string,
  ): void {
    if (!this.canAssessRestructuringRequest() ||
        !this.isRestructuringRequestable(application) ||
        this.assessingRestructuringRequestApplicationId() ||
        !this.hasUnassessedRestructuringRequest(application, requestId)) return;

    if (this.restructuringAssessmentFormRequestId() === requestId) {
      this.closeRestructuringAssessmentForm();
      return;
    }

    this.restructuringAssessmentFormRequestId.set(requestId);
    this.restructuringAssessmentDraft = this.emptyRestructuringAssessmentDraft();
    this.clearMessages();
  }

  protected assessRestructuringRequest(
    form: NgForm,
    application: LoanApplication,
    requestId: string,
  ): void {
    if (form.invalid || !this.canAssessRestructuringRequest() ||
        !this.isRestructuringRequestable(application) ||
        !this.hasUnassessedRestructuringRequest(application, requestId) ||
        this.assessingRestructuringRequestApplicationId()) {
      form.control.markAllAsTouched();
      return;
    }
    if (!this.restructuringAssessmentDraft.assessmentNotes.trim()) {
      this.actionError.set('Restructuring assessment notes are required.');
      return;
    }

    const generation = this.organizationGeneration;
    const payload: LoanApplicationRestructuringAssessmentPayload = {
      assessmentNotes: this.restructuringAssessmentDraft.assessmentNotes.trim(),
    };
    this.actionError.set(null);
    this.successMessage.set(null);
    this.assessingRestructuringRequestApplicationId.set(application.id);
    this.api.assessRestructuringRequest(application.id, requestId, payload).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) {
          this.assessingRestructuringRequestApplicationId.set(null);
        }
      }),
    ).subscribe({
      next: (assessed) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((applications) =>
          applications.map((item) => item.id === assessed.id ? assessed : item));
        this.closeRestructuringAssessmentForm();
        this.successMessage.set('Restructuring request assessment recorded. No loan terms or status were changed.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected hasUnassessedRestructuringRequest(
    application: LoanApplication,
    requestId: string,
  ): boolean {
    return application.restructuringRequests
      .some((request) => request.id === requestId && request.assessment === null);
  }

  protected toggleRestructuringApprovalForm(application: LoanApplication, requestId: string): void {
    if (!this.canApproveRestructuring() || this.approvingRestructuringRequestApplicationId()) return;
    if (this.restructuringApprovalFormRequestId() === requestId) {
      this.restructuringApprovalFormRequestId.set(null);
      return;
    }
    const request = application.restructuringRequests.find((item) => item.id === requestId);
    if (!request?.assessment || request.status !== LoanApplicationRestructuringStatus.Pending) return;
    this.restructuringApprovalFormRequestId.set(requestId);
    this.restructuringApprovalDraft = {
      replacementPrincipalAmount: application.loanAccount?.principalOutstanding ?? 0,
      replacementTermMonths: application.repaymentSchedule?.termMonths ?? 0,
      effectiveDate: this.localDateToday(),
      approvalNotes: '',
    };
    this.clearMessages();
  }

  protected approveRestructuringRequest(
    form: NgForm,
    application: LoanApplication,
    requestId: string,
  ): void {
    if (form.invalid || !this.canApproveRestructuring() ||
        this.approvingRestructuringRequestApplicationId()) {
      form.control.markAllAsTouched();
      return;
    }
    const amount = Number(this.restructuringApprovalDraft.replacementPrincipalAmount);
    const term = Number(this.restructuringApprovalDraft.replacementTermMonths);
    if (!Number.isFinite(amount) || amount <= 0 ||
        !Number.isInteger(term) || term <= 0 ||
        !this.restructuringApprovalDraft.effectiveDate ||
        !this.restructuringApprovalDraft.approvalNotes.trim()) {
      this.actionError.set('Replacement principal, positive term, effective date, and approval notes are required.');
      return;
    }
    const payload: LoanApplicationRestructuringApprovalPayload = {
      replacementPrincipalAmount: amount,
      replacementTermMonths: term,
      effectiveDate: this.restructuringApprovalDraft.effectiveDate,
      approvalNotes: this.restructuringApprovalDraft.approvalNotes.trim(),
    };
    const generation = this.organizationGeneration;
    this.actionError.set(null);
    this.successMessage.set(null);
    this.approvingRestructuringRequestApplicationId.set(application.id);
    this.api.approveRestructuringRequest(application.id, requestId, payload).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) {
          this.approvingRestructuringRequestApplicationId.set(null);
        }
      }),
    ).subscribe({
      next: (updated) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((items) =>
          items.map((item) => item.id === updated.id ? updated : item));
        this.restructuringApprovalFormRequestId.set(null);
        this.successMessage.set('Restructuring approved; the replacement schedule and balance were applied.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected hasRestructuringForm(application: LoanApplication): boolean {
    if (this.restructuringRequestFormApplicationId() === application.id) return true;
    const requestId = this.restructuringAssessmentFormRequestId();
    return !!requestId && application.restructuringRequests
      .some((request) => request.id === requestId);
  }

  protected editApplication(application: LoanApplication): void {
    if (!this.canCreateDraft() || this.isSaving()) return;
    void this.router.navigateByUrl(`/loan-applications/${application.id}/edit`);
  }

  protected cancelForm(): void {
    this.editingApplicationId.set(null);
    this.draft = this.emptyDraft();
    this.clearMessages();
    if (this.router.url.endsWith('/loan-applications/create')) {
      void this.router.navigateByUrl('/loan-applications/index');
    }
  }

  protected saveApplication(form: NgForm): void {
    if (form.invalid || !this.canCreateDraft() || this.isSaving()) {
      form.control.markAllAsTouched();
      return;
    }

    const generation = this.organizationGeneration;
    const editingId = this.editingApplicationId();
    const payload: LoanApplicationPayload = {
      branchId: this.draft.branchId,
      customerId: this.draft.customerId,
      loanProductId: this.draft.loanProductId,
      requestedAmount: Number(this.draft.requestedAmount),
      purpose: this.draft.purpose?.trim() || null,
    };
    const amountText = String(payload.requestedAmount);
    if (!payload.customerId || !payload.loanProductId ||
        !Number.isFinite(payload.requestedAmount) ||
        payload.requestedAmount <= 0 ||
        payload.requestedAmount > 99_999_999_999_999.9999 ||
        (amountText.split('.')[1]?.length ?? 0) > 4) {
      this.actionError.set('Select a customer and active product, and enter a positive amount with at most four decimal places.');
      return;
    }

    this.clearMessages();
    this.isSaving.set(true);
    const request = editingId
      ? this.api.update(editingId, payload)
      : this.api.create(payload);

    request.pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.isSaving.set(false);
      }),
    ).subscribe({
      next: (application) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((applications) => {
          const index = applications.findIndex((item) => item.id === application.id);
          if (index < 0) return [application, ...applications];
          return applications.map((item) => item.id === application.id ? application : item);
        });
        void this.router.navigateByUrl('/loan-applications/index');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected submitApplication(application: LoanApplication): void {
    if (!this.canSubmit() ||
        application.status !== LoanApplicationStatus.Draft ||
        this.submittingApplicationId()) return;

    const generation = this.organizationGeneration;
    this.actionError.set(null);
    this.successMessage.set(null);
    this.submittingApplicationId.set(application.id);
    this.api.submit(application.id).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.submittingApplicationId.set(null);
      }),
    ).subscribe({
      next: (submitted) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((applications) =>
          applications.map((item) => item.id === submitted.id ? submitted : item));
        this.successMessage.set('Application submitted for eligibility review. No lending decision has been made.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected toggleAssessmentForm(application: LoanApplication): void {
    if (!this.canAssess() ||
        !this.isAssessable(application) ||
        this.assessingApplicationId()) return;

    if (this.reviewingApplicationId() === application.id) {
      this.reviewingApplicationId.set(null);
      this.assessmentDraft = this.emptyAssessmentDraft();
      return;
    }

    this.reviewingApplicationId.set(application.id);
    this.assessmentDraft = this.emptyAssessmentDraft();
    this.clearMessages();
  }

  protected assessApplication(form: NgForm, application: LoanApplication): void {
    if (form.invalid || !this.canAssess() || !this.isAssessable(application) ||
        this.assessingApplicationId()) {
      form.control.markAllAsTouched();
      return;
    }
    if (this.assessmentDraft.decision === null || !this.assessmentDraft.notes.trim()) {
      this.actionError.set('Select a decision and enter assessment notes.');
      return;
    }

    const generation = this.organizationGeneration;
    this.actionError.set(null);
    this.successMessage.set(null);
    this.assessingApplicationId.set(application.id);
    this.api.assessEligibility(
      application.id,
      this.assessmentDraft.decision,
      this.assessmentDraft.notes.trim(),
    ).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.assessingApplicationId.set(null);
      }),
    ).subscribe({
      next: (assessed) => {
        if (generation !== this.organizationGeneration) return;
        const decisionLabel = this.decisionLabel(this.assessmentDraft.decision);
        this.applications.update((applications) =>
          applications.map((item) => item.id === assessed.id ? assessed : item));
        this.reviewingApplicationId.set(null);
        this.assessmentDraft = this.emptyAssessmentDraft();
        this.successMessage.set(`Eligibility outcome recorded: ${decisionLabel}. This is not a loan approval.`);
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected toggleApprovalForm(application: LoanApplication): void {
    if (!this.canApprove() ||
        !this.isApprovable(application) ||
        this.decidingApplicationId()) return;

    if (this.approvalFormApplicationId() === application.id) {
      this.approvalFormApplicationId.set(null);
      this.approvalDraft = this.emptyApprovalDraft();
      return;
    }

    this.approvalFormApplicationId.set(application.id);
    this.approvalDraft = this.emptyApprovalDraft();
    this.clearMessages();
  }

  protected decideApproval(form: NgForm, application: LoanApplication): void {
    if (form.invalid || !this.canApprove() || !this.isApprovable(application) ||
        this.decidingApplicationId()) {
      form.control.markAllAsTouched();
      return;
    }
    if (this.approvalDraft.decision === null || !this.approvalDraft.notes.trim()) {
      this.actionError.set('Select an approval decision and enter notes.');
      return;
    }

    const generation = this.organizationGeneration;
    const decisionLabel = this.approvalDecisionLabel(this.approvalDraft.decision);
    this.actionError.set(null);
    this.successMessage.set(null);
    this.decidingApplicationId.set(application.id);
    this.api.recordApprovalDecision(
      application.id,
      this.approvalDraft.decision,
      this.approvalDraft.notes.trim(),
    ).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.decidingApplicationId.set(null);
      }),
    ).subscribe({
      next: (decided) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((applications) =>
          applications.map((item) => item.id === decided.id ? decided : item));
        this.approvalFormApplicationId.set(null);
        this.approvalDraft = this.emptyApprovalDraft();
        this.successMessage.set(`${decisionLabel} decision recorded. No loan terms, sanction, or disbursement were created.`);
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected toggleSecurityForm(
    application: LoanApplication,
    formType: 'guarantor' | 'collateral',
  ): void {
    if (!this.canCaptureSecurity() ||
        !this.isApprovable(application) ||
        this.savingSecurityApplicationId()) return;

    if (this.securityFormApplicationId() === application.id &&
        this.securityFormType() === formType) {
      this.closeSecurityForm();
      return;
    }

    this.securityFormApplicationId.set(application.id);
    this.securityFormType.set(formType);
    this.guarantorDraft = this.emptyGuarantorDraft();
    this.collateralDraft = this.emptyCollateralDraft();
    this.collateralOptions.set(null);
    if (formType === 'collateral') this.loadCollateralOptions(application);
    this.clearMessages();
  }

  protected changeCollateralSource(source: LoanApplicationCollateralSource): void {
    this.collateralDraft.source = source;
    this.collateralDraft.shareAccountId = '';
    this.collateralDraft.depositAccountId = '';
    this.collateralDraft.pledgedAmount = null;
  }

  protected selectCollateralAccount(accountId: string): void {
    if (this.collateralDraft.source === LoanApplicationCollateralSource.ShareAccount) {
      this.collateralDraft.shareAccountId = accountId;
    } else if (this.collateralDraft.source === LoanApplicationCollateralSource.DepositAccount) {
      this.collateralDraft.depositAccountId = accountId;
    }
    this.collateralDraft.pledgedAmount = null;
  }

  protected collateralAccountOptions(): SelectFieldOption[] {
    const accounts = this.collateralDraft.source === LoanApplicationCollateralSource.ShareAccount
      ? this.collateralOptions()?.shareAccounts ?? []
      : this.collateralDraft.source === LoanApplicationCollateralSource.DepositAccount
        ? this.collateralOptions()?.depositAccounts ?? []
        : [];
    return accounts.map((account) => ({
      value: account.id,
      label: `${compactIdentifier(account.accountReference)} — ${account.productName} · Balance ${account.currencyCode} ${account.currentValue.toFixed(4)} · ${account.availableAmount.toFixed(4)} available to pledge`,
    }));
  }

  protected selectedCollateralAccount(): LoanCollateralAccountOption | null {
    const accountId = this.collateralDraft.source === LoanApplicationCollateralSource.ShareAccount
      ? this.collateralDraft.shareAccountId
      : this.collateralDraft.source === LoanApplicationCollateralSource.DepositAccount
        ? this.collateralDraft.depositAccountId
        : '';
    if (!accountId) return null;
    const accounts = this.collateralDraft.source === LoanApplicationCollateralSource.ShareAccount
      ? this.collateralOptions()?.shareAccounts
      : this.collateralOptions()?.depositAccounts;
    return accounts?.find((account) => account.id === accountId) ?? null;
  }

  private loadCollateralOptions(application: LoanApplication): void {
    const requestId = ++this.collateralOptionsRequestId;
    const generation = this.organizationGeneration;
    this.loadingCollateralOptions.set(true);
    this.api.getCollateralOptions(application.id).pipe(
      finalize(() => {
        if (requestId === this.collateralOptionsRequestId) this.loadingCollateralOptions.set(false);
      }),
    ).subscribe({
      next: (options) => {
        if (generation === this.organizationGeneration && requestId === this.collateralOptionsRequestId) {
          this.collateralOptions.set(options);
        }
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration && requestId === this.collateralOptionsRequestId) {
          this.actionError.set(this.describeError(error));
        }
      },
    });
  }

  protected recordGuarantor(form: NgForm, application: LoanApplication): void {
    if (form.invalid || !this.canCaptureSecurity() ||
        !this.isApprovable(application) ||
        this.savingSecurityApplicationId()) {
      form.control.markAllAsTouched();
      return;
    }
    if (!this.guarantorDraft.guarantorCustomerId ||
        this.guarantorDraft.guarantorCustomerId === application.customerId) {
      this.actionError.set('Select another organization customer as guarantor.');
      return;
    }

    const generation = this.organizationGeneration;
    const payload: LoanApplicationGuarantorPayload = {
      guarantorCustomerId: this.guarantorDraft.guarantorCustomerId,
      relationship: this.guarantorDraft.relationship.trim(),
      notes: this.guarantorDraft.notes.trim() || null,
    };
    this.actionError.set(null);
    this.successMessage.set(null);
    this.savingSecurityApplicationId.set(application.id);
    this.api.addGuarantor(application.id, payload).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.savingSecurityApplicationId.set(null);
      }),
    ).subscribe({
      next: (updated) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((applications) =>
          applications.map((item) => item.id === updated.id ? updated : item));
        this.closeSecurityForm();
        this.successMessage.set('Guarantor information recorded. It does not create or confirm a guarantee.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected recordCollateral(form: NgForm, application: LoanApplication): void {
    if (form.invalid || !this.canCaptureSecurity() ||
        !this.isApprovable(application) ||
        this.savingSecurityApplicationId()) {
      form.control.markAllAsTouched();
      return;
    }

    const source = this.collateralDraft.source;
    const account = this.selectedCollateralAccount();
    if (source !== LoanApplicationCollateralSource.Other &&
        (!account || !this.collateralDraft.pledgedAmount ||
         this.collateralDraft.pledgedAmount > account.availableAmount)) {
      this.actionError.set('Select an eligible account and enter a pledged amount within its available value.');
      return;
    }

    const generation = this.organizationGeneration;
    const payload: LoanApplicationCollateralPayload = {
      ownerCustomerId: source === LoanApplicationCollateralSource.Other
        ? this.collateralDraft.ownerCustomerId || null
        : application.customerId,
      type: source === LoanApplicationCollateralSource.Other
        ? this.collateralDraft.type.trim()
        : source === LoanApplicationCollateralSource.ShareAccount ? 'Share account' : 'Deposit account',
      description: source === LoanApplicationCollateralSource.Other
        ? this.collateralDraft.description.trim()
        : `${compactIdentifier(account!.accountReference)} — ${account!.productName}`,
      notes: this.collateralDraft.notes.trim() || null,
      source,
      shareAccountId: source === LoanApplicationCollateralSource.ShareAccount
        ? this.collateralDraft.shareAccountId
        : null,
      depositAccountId: source === LoanApplicationCollateralSource.DepositAccount
        ? this.collateralDraft.depositAccountId
        : null,
      pledgedAmount: source === LoanApplicationCollateralSource.Other
        ? null
        : this.collateralDraft.pledgedAmount,
    };
    this.actionError.set(null);
    this.successMessage.set(null);
    this.savingSecurityApplicationId.set(application.id);
    this.api.addCollateral(application.id, payload).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.savingSecurityApplicationId.set(null);
      }),
    ).subscribe({
      next: (updated) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((applications) =>
          applications.map((item) => item.id === updated.id ? updated : item));
        this.closeSecurityForm();
        this.successMessage.set(source === LoanApplicationCollateralSource.Other
          ? 'Collateral description recorded. No value, ownership, or legal status was assessed.'
          : 'Collateral hold recorded. Incoming funds remain allowed; withdrawals cannot use the pledged amount.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected startCollateralRelease(collateralId: string): void {
    this.collateralReleaseFormId.set(collateralId);
    this.collateralReleaseNotes.set('');
  }

  protected cancelCollateralRelease(): void {
    this.collateralReleaseFormId.set(null);
    this.collateralReleaseNotes.set('');
  }

  protected releaseCollateral(
    form: NgForm,
    application: LoanApplication,
    collateralId: string,
  ): void {
    if (form.invalid || !this.canCaptureSecurity() || this.releasingCollateralId()) {
      form.control.markAllAsTouched();
      return;
    }

    const generation = this.organizationGeneration;
    const payload: ReleaseLoanApplicationCollateralPayload = {
      notes: this.collateralReleaseNotes().trim(),
    };
    this.actionError.set(null);
    this.successMessage.set(null);
    this.releasingCollateralId.set(collateralId);
    this.api.releaseCollateral(application.id, collateralId, payload).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.releasingCollateralId.set(null);
      }),
    ).subscribe({
      next: (updated) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((applications) =>
          applications.map((item) => item.id === updated.id ? updated : item));
        this.cancelCollateralRelease();
        this.successMessage.set('Collateral hold released.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected collateralOwnerName(ownerCustomerId: string | null): string {
    return ownerCustomerId ? this.customerName(ownerCustomerId) : 'Not specified';
  }

  protected userDisplayName(application: LoanApplication, userId: string | null): string {
    const displayName = userId ? application.userDisplayNames?.[userId]?.trim() : null;
    return displayName || 'Unknown user';
  }

  protected toggleSanctionForm(application: LoanApplication): void {
    if (!this.canSanction() ||
        !this.isSanctionable(application) ||
        this.sanctioningApplicationId()) return;

    if (this.sanctionFormApplicationId() === application.id) {
      this.closeSanctionForm();
      return;
    }

    this.sanctionFormApplicationId.set(application.id);
    this.sanctionDraft = {
      sanctionedAmount: application.requestedAmount,
      termMonths: application.effectivePolicy?.minimumTermMonths ?? null,
      notes: '',
    };
    this.clearMessages();
  }

  protected recordSanction(form: NgForm, application: LoanApplication): void {
    if (form.invalid || !this.canSanction() ||
        !this.isSanctionable(application) ||
        this.sanctioningApplicationId()) {
      form.control.markAllAsTouched();
      return;
    }

    const sanctionedAmount = Number(this.sanctionDraft.sanctionedAmount);
    const amountText = String(sanctionedAmount);
    if (!Number.isFinite(sanctionedAmount) ||
        sanctionedAmount <= 0 ||
        sanctionedAmount > application.requestedAmount ||
        (amountText.split('.')[1]?.length ?? 0) > 4) {
      this.actionError.set('Enter a positive sanction amount no greater than the request, with at most four decimal places.');
      return;
    }
    if (!this.sanctionDraft.notes.trim()) {
      this.actionError.set('Sanction notes are required.');
      return;
    }
    const policy = application.effectivePolicy;
    const termMonths = Number(this.sanctionDraft.termMonths);
    if (!policy ||
        this.missingSanctionPolicySettings(application).length > 0 ||
        !Number.isInteger(termMonths) ||
        termMonths < (policy.minimumTermMonths ?? Number.POSITIVE_INFINITY) ||
        termMonths > (policy.maximumTermMonths ?? Number.NEGATIVE_INFINITY)) {
      this.actionError.set('Choose a term within the complete effective product policy before recording the sanction.');
      return;
    }

    const generation = this.organizationGeneration;
    const payload: LoanApplicationSanctionPayload = {
      sanctionedAmount,
      termMonths,
      notes: this.sanctionDraft.notes.trim(),
    };
    this.actionError.set(null);
    this.successMessage.set(null);
    this.sanctioningApplicationId.set(application.id);
    this.api.recordSanction(application.id, payload).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.sanctioningApplicationId.set(null);
      }),
    ).subscribe({
      next: (sanctioned) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((applications) =>
          applications.map((item) => item.id === sanctioned.id ? sanctioned : item));
        this.closeSanctionForm();
        this.successMessage.set('Sanction and approved term recorded. Schedule and charges are not yet calculated.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeError(error));
      },
    });
  }

  protected customerLabel(customer: CustomerSummary): string {
    if (customer.customerType === CustomerType.Organization) {
      return customer.organizationName ?? 'Unnamed organization';
    }
    return [customer.firstName, customer.lastName].filter(Boolean).join(' ') || 'Unnamed individual';
  }

  protected customerName(customerId: string): string {
    const customer = this.customers().find((item) => item.id === customerId);
    return customer ? this.customerLabel(customer) : 'Customer unavailable';
  }

  protected productLabel(product: LoanProduct): string {
    return `${product.name} - ${this.productTypeLabel(product.type)}`;
  }

  protected productName(productId: string): string {
    const product = this.loanProducts().find((item) => item.id === productId);
    return product ? this.productLabel(product) : 'Loan product unavailable';
  }

  protected productTypeLabel(type: LoanProductType): string {
    return this.productTypes.find((item) => item.value === type)?.label ?? 'Unknown';
  }

  protected formatAmount(application: LoanApplication): string {
    return `${application.currencyCode} ${application.requestedAmount.toFixed(4)}`;
  }

  protected statusLabel(status: LoanApplicationStatus): string {
    switch (status) {
      case LoanApplicationStatus.Draft: return 'Draft';
      case LoanApplicationStatus.Submitted: return 'Submitted for eligibility review';
      case LoanApplicationStatus.Eligible: return 'Eligible';
      case LoanApplicationStatus.Ineligible: return 'Not eligible';
      case LoanApplicationStatus.MoreInformationRequired: return 'More information required';
      case LoanApplicationStatus.Approved: return 'Approved';
      case LoanApplicationStatus.Declined: return 'Declined';
      case LoanApplicationStatus.Sanctioned: return 'Sanctioned';
      case LoanApplicationStatus.DisbursementRecorded: return 'Disbursed';
      case LoanApplicationStatus.RepaymentScheduleRecorded: return 'Principal schedule recorded (record only)';
      case LoanApplicationStatus.RepaymentRecorded: return 'Repayment entry recorded (tracking only)';
      default: return 'Unknown';
    }
  }

  protected loanAccountStatusLabel(status: LoanAccountStatus): string {
    return status === LoanAccountStatus.Active ? 'Active' : 'Closed';
  }

  protected loanAccountEntryTypeLabel(type: LoanAccountSubledgerEntryType): string {
    switch (type) {
      case LoanAccountSubledgerEntryType.Disbursement: return 'Disbursement';
      case LoanAccountSubledgerEntryType.PrincipalRepayment: return 'Principal repayment';
      case LoanAccountSubledgerEntryType.InterestAccrual: return 'Interest accrual';
      case LoanAccountSubledgerEntryType.ChargeAssessment: return 'Charge assessment';
      case LoanAccountSubledgerEntryType.Reversal: return 'Reversal';
      default: return 'Unknown entry';
    }
  }

  protected decisionLabel(decision: LoanEligibilityDecision | null): string {
    return this.eligibilityDecisions.find((item) => item.value === decision)?.label ?? 'Unknown';
  }

  protected approvalDecisionLabel(decision: LoanApprovalDecision | null): string {
    return this.approvalDecisions.find((item) => item.value === decision)?.label ?? 'Unknown';
  }

  protected isAssessable(application: LoanApplication): boolean {
    return application.status === LoanApplicationStatus.Submitted ||
      application.status === LoanApplicationStatus.MoreInformationRequired;
  }

  protected isApprovable(application: LoanApplication): boolean {
    return application.status === LoanApplicationStatus.Eligible;
  }

  protected isSanctionable(application: LoanApplication): boolean {
    return application.status === LoanApplicationStatus.Approved && application.sanction === null;
  }

  protected missingSanctionPolicySettings(application: LoanApplication): string[] {
    const policy = application.effectivePolicy;
    if (!policy) return ['effective policy version'];
    const missing: string[] = [];
    if (policy.annualRatePercent === null) missing.push('annual rate');
    if (policy.interestCalculationMethod === null) missing.push('interest calculation method');
    if (policy.minimumTermMonths === null) missing.push('minimum term');
    if (policy.maximumTermMonths === null) missing.push('maximum term');
    if (policy.repaymentFrequency === null) missing.push('repayment frequency');
    if (policy.gracePeriodDays === null) missing.push('grace period');
    if (policy.processingFeePercent === null) missing.push('processing fee');
    if (policy.lateFeePercent === null) missing.push('late fee');
    if (policy.requiresGuarantor === null) missing.push('guarantor requirement');
    if (policy.requiresCollateral === null) missing.push('collateral requirement');
    return missing;
  }

  protected isDisbursementRecordable(application: LoanApplication): boolean {
    return application.status === LoanApplicationStatus.Sanctioned &&
      application.sanction !== null &&
      application.disbursementRecord === null &&
      !application.disbursementRequests.some((request) =>
        request.status === LoanDisbursementRequestStatus.Pending);
  }

  protected isRepaymentScheduleRecordable(application: LoanApplication): boolean {
    return application.status === LoanApplicationStatus.DisbursementRecorded &&
      application.disbursementRecord !== null &&
      application.repaymentSchedule === null;
  }

  protected isRepayable(application: LoanApplication): boolean {
    return (application.status === LoanApplicationStatus.RepaymentScheduleRecorded ||
      application.status === LoanApplicationStatus.RepaymentRecorded) &&
      this.repayableInstallments(application).length > 0;
  }

  private loadApplications(generation: number, editId: string | null, page: number): void {
    const requestGeneration = ++this.applicationsRequestGeneration;
    this.isLoadingApplications.set(true);
    const finalizeLoading = () => {
      if (generation === this.organizationGeneration &&
          requestGeneration === this.applicationsRequestGeneration) {
        this.isLoadingApplications.set(false);
      }
    };

    if (editId) {
      this.api.getById(editId).pipe(finalize(finalizeLoading)).subscribe({
        next: (application) => {
          if (generation !== this.organizationGeneration ||
              requestGeneration !== this.applicationsRequestGeneration) return;
          this.applications.set([application]);
          this.totalCount.set(1);
          const repaymentInstallmentId = this.route.snapshot.queryParamMap.get('repaymentInstallment');
          if (this.isDetailPage && repaymentInstallmentId && this.canRecordRepayment()) {
            this.toggleRepaymentForm(application, repaymentInstallmentId);
          }
          if (this.isEditPage && application.status === LoanApplicationStatus.Draft) {
            this.editingApplicationId.set(application.id);
            this.draft = {
              branchId: application.branchId ?? this.branchOptions.assignedBranchId(),
              customerId: application.customerId,
              loanProductId: application.loanProductId,
              requestedAmount: application.requestedAmount,
              purpose: application.purpose ?? '',
            };
          } else if (this.isEditPage) {
            this.pageError.set('Only draft applications can be edited.');
          }
        },
        error: (error: unknown) => {
          if (generation === this.organizationGeneration &&
              requestGeneration === this.applicationsRequestGeneration) {
            this.pageError.set(this.describeError(error));
          }
        },
      });
      return;
    }

    if (!this.isIndexPage) {
      this.isLoadingApplications.set(false);
      return;
    }

    this.api.listPage(page, this.pageSize).pipe(finalize(finalizeLoading)).subscribe({
      next: (result) => {
        if (generation !== this.organizationGeneration ||
            requestGeneration !== this.applicationsRequestGeneration) return;
        this.applications.set(result.items);
        this.totalCount.set(result.totalCount);
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration &&
            requestGeneration === this.applicationsRequestGeneration) {
          this.pageError.set(this.describeError(error));
        }
      },
    });
  }

  private loadDisbursementOptions(applicationId: string): void {
    const generation = this.organizationGeneration;
    const requestId = ++this.disbursementOptionsRequestId;
    this.loadingDisbursementOptions.set(true);
    this.api.getDisbursementOptions(applicationId).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration &&
            requestId === this.disbursementOptionsRequestId &&
            this.disbursementFormApplicationId() === applicationId) {
          this.loadingDisbursementOptions.set(false);
        }
      }),
    ).subscribe({
      next: (options) => {
        if (generation === this.organizationGeneration &&
            requestId === this.disbursementOptionsRequestId &&
            this.disbursementFormApplicationId() === applicationId) {
          this.disbursementOptions.set(options);
        }
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration &&
            requestId === this.disbursementOptionsRequestId &&
            this.disbursementFormApplicationId() === applicationId) {
          this.actionError.set(this.describeError(error));
        }
      },
    });
  }

  private loadCustomers(generation: number): void {
    this.isLoadingCustomers.set(true);
    this.customersApi.list().pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.isLoadingCustomers.set(false);
      }),
    ).subscribe({
      next: (customers) => {
        if (generation === this.organizationGeneration) this.customers.set(customers);
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.customerError.set(this.describeError(error));
      },
    });
  }

  private loadLoanProducts(generation: number): void {
    this.isLoadingProducts.set(true);
    this.productsApi.list().pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.isLoadingProducts.set(false);
      }),
    ).subscribe({
      next: (products) => {
        if (generation === this.organizationGeneration) this.loanProducts.set(products);
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.productError.set(this.describeError(error));
      },
    });
  }

  private emptyDraft(): LoanApplicationPayload {
    return {
      branchId: this.branchOptions.assignedBranchId(),
      customerId: '',
      loanProductId: '',
      requestedAmount: 0,
      purpose: '',
    };
  }

  private emptyAssessmentDraft(): {
    decision: LoanEligibilityDecision | null;
    notes: string;
  } {
    return { decision: null, notes: '' };
  }

  private emptyApprovalDraft(): {
    decision: LoanApprovalDecision | null;
    notes: string;
  } {
    return { decision: null, notes: '' };
  }

  private emptyGuarantorDraft(): {
    guarantorCustomerId: string;
    relationship: string;
    notes: string;
  } {
    return { guarantorCustomerId: '', relationship: '', notes: '' };
  }

  private emptyCollateralDraft(): {
    source: LoanApplicationCollateralSource;
    shareAccountId: string;
    depositAccountId: string;
    pledgedAmount: number | null;
    ownerCustomerId: string;
    type: string;
    description: string;
    notes: string;
  } {
    return {
      source: LoanApplicationCollateralSource.Other,
      shareAccountId: '',
      depositAccountId: '',
      pledgedAmount: null,
      ownerCustomerId: '',
      type: '',
      description: '',
      notes: '',
    };
  }

  private emptySanctionDraft(): {
    sanctionedAmount: number | null;
    termMonths: number | null;
    notes: string;
  } {
    return { sanctionedAmount: null, termMonths: null, notes: '' };
  }

  private emptyDisbursementDraft(): {
    amount: number | null;
    idempotencyKey: string;
    channel: LoanDisbursementChannel;
    tellerSessionId: string;
    fundingAccountId: string;
    bankTransferReference: string;
    bankTransferDate: string;
    notes: string;
  } {
    return {
      amount: null,
      idempotencyKey: '',
      channel: LoanDisbursementChannel.TellerCash,
      tellerSessionId: '',
      fundingAccountId: '',
      bankTransferReference: '',
      bankTransferDate: '',
      notes: '',
    };
  }

  private emptyRepaymentScheduleDraft(): {
    installments: { dueDate: string; principalAmount: number | null }[];
    notes: string;
  } {
    return { installments: [{ dueDate: '', principalAmount: null }], notes: '' };
  }

  private emptyRepaymentDraft(): {
    installmentId: string;
    amount: number | null;
    paymentDate: string;
    notes: string;
    idempotencyKey: string;
    channel: LoanRepaymentChannel;
    fundingAccountId: string | null;
    tellerSessionId: string | null;
    bankTransferReference: string;
  } {
    return {
      installmentId: '',
      amount: null,
      paymentDate: '',
      notes: '',
      idempotencyKey: '',
      channel: LoanRepaymentChannel.BankTransfer,
      fundingAccountId: null,
      tellerSessionId: null,
      bankTransferReference: '',
    };
  }

  private closeSecurityForm(): void {
    this.collateralOptionsRequestId++;
    this.collateralOptions.set(null);
    this.loadingCollateralOptions.set(false);
    this.securityFormApplicationId.set(null);
    this.securityFormType.set(null);
    this.guarantorDraft = this.emptyGuarantorDraft();
    this.collateralDraft = this.emptyCollateralDraft();
  }

  private closeSanctionForm(): void {
    this.sanctionFormApplicationId.set(null);
    this.sanctionDraft = this.emptySanctionDraft();
  }

  private closeDisbursementForm(): void {
    this.disbursementOptionsRequestId++;
    this.disbursementFormApplicationId.set(null);
    this.disbursementDraft = this.emptyDisbursementDraft();
    this.disbursementOptions.set(null);
    this.loadingDisbursementOptions.set(false);
  }

  private closeRepaymentScheduleForm(): void {
    this.repaymentScheduleFormApplicationId.set(null);
    this.repaymentScheduleDraft = this.emptyRepaymentScheduleDraft();
  }

  private closeRepaymentForm(): void {
    this.repaymentFormApplicationId.set(null);
    this.repaymentDraft = this.emptyRepaymentDraft();
  }

  private closeReceiptConfirmationForm(): void {
    this.receiptConfirmationEntryId.set(null);
    this.receiptConfirmationDraft = { evidenceNotes: '' };
  }

  private emptyRestructuringRequestDraft(): LoanApplicationRestructuringRequestPayload {
    return { idempotencyKey: crypto.randomUUID(), requestNotes: '' };
  }

  private emptyRestructuringAssessmentDraft(): LoanApplicationRestructuringAssessmentPayload {
    return { assessmentNotes: '' };
  }

  private emptyRestructuringApprovalDraft(): LoanApplicationRestructuringApprovalPayload {
    return {
      replacementPrincipalAmount: 0,
      replacementTermMonths: 0,
      effectiveDate: '',
      approvalNotes: '',
    };
  }

  private closeRestructuringRequestForm(): void {
    this.restructuringRequestFormApplicationId.set(null);
    this.restructuringRequestDraft = this.emptyRestructuringRequestDraft();
  }

  private closeRestructuringAssessmentForm(): void {
    this.restructuringAssessmentFormRequestId.set(null);
    this.restructuringAssessmentDraft = this.emptyRestructuringAssessmentDraft();
  }

  private localDateToday(): string {
    const today = new Date();
    return `${today.getFullYear()}-${String(today.getMonth() + 1).padStart(2, '0')}-${String(today.getDate()).padStart(2, '0')}`;
  }

  private clearMessages(): void {
    this.actionError.set(null);
    this.successMessage.set(null);
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 0) return 'The server could not be reached. Check the connection and try again.';
      if (error.status === 403) return 'Your role lacks one or more required permissions for this action.';
      if (error.status === 404) return 'The selected customer or loan product could not be found in this organization.';
      if (error.status === 409) return typeof error.error === 'string' ? error.error : 'The application can no longer be changed.';
      if (error.status >= 500) return 'The server could not complete the request. Try again later.';
      if (typeof error.error === 'string' && error.error.trim()) return error.error;
    }
    return 'The request could not be completed. Try again.';
  }
}
