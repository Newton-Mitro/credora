import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, effect, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule, NgForm } from '@angular/forms';
import { finalize, Observable } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { IdentifierDisplayComponent } from '../shared/identifier-display.component';
import { SelectFieldComponent, SelectFieldOption } from '../shared/forms/select-field.component';
import { TextareaFieldComponent } from '../shared/forms/textarea-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { AppIconComponent } from '../shared/app-icon.component';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { PaginationComponent } from '../shared/pagination.component';
import { UserFeedbackService } from '../shared/user-feedback.service';
import {
  CreatePaymentRequest,
  PaymentMethod,
  PaymentStatus,
  PaymentTransaction,
  PaymentsApiService,
} from './payments-api.service';

@Component({
  selector: 'app-payments-page',
  imports: [
    DatePipe,
    FormsModule,
    AppIconComponent,
    IdentifierDisplayComponent,
    PaginationComponent,
    SelectFieldComponent,
    TextareaFieldComponent,
    TextFieldComponent,
  ],
  templateUrl: './payments-page.component.html',
})
export class PaymentsPageComponent {
  protected readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly api = inject(PaymentsApiService);
  private readonly feedback = inject(UserFeedbackService);
  private requestGeneration = 0;
  private readonly refreshVersion = signal(0);
  private idempotencyFingerprint: string | null = null;
  private idempotencyKey: string | null = null;

  protected readonly page = signal(1);
  protected readonly pageSize = DEFAULT_PAGE_SIZE;
  protected readonly totalCount = signal(0);
  protected readonly payments = signal<PaymentTransaction[]>([]);
  protected readonly isLoading = signal(false);
  protected readonly isCreating = signal(false);
  protected readonly activeAction = signal<string | null>(null);
  protected readonly pageError = signal('');
  protected readonly createError = signal('');
  protected readonly successMessage = signal('');
  protected readonly expandedPaymentId = signal<string | null>(null);
  protected readonly showCreateForm = signal(false);
  protected readonly PaymentMethod = PaymentMethod;
  protected readonly PaymentStatus = PaymentStatus;
  protected readonly methods: readonly SelectFieldOption[] = [
    { value: PaymentMethod.Cash, label: 'Cash' },
    { value: PaymentMethod.Bank, label: 'Bank' },
    { value: PaymentMethod.Cheque, label: 'Cheque' },
    { value: PaymentMethod.MobileFinancialService, label: 'Mobile financial service' },
    { value: PaymentMethod.Gateway, label: 'Gateway' },
  ];

  protected readonly hasActiveOrganization = computed(() => !!this.auth.activeOrganizationId());
  protected readonly canRead = computed(() =>
    this.auth.hasActiveOrganizationPermission('payments.read'),
  );
  protected readonly canRecord = computed(() =>
    this.auth.hasActiveOrganizationPermission('payments.record'),
  );
  protected readonly canConfirm = computed(() =>
    this.auth.hasActiveOrganizationPermission('payments.confirm'),
  );
  protected readonly canReconcile = computed(() =>
    this.auth.hasActiveOrganizationPermission('payments.reconcile'),
  );
  protected readonly canAccess = computed(() =>
    this.canRead() || this.canRecord() || this.canConfirm() || this.canReconcile(),
  );

  protected paymentMethodLabel(method: PaymentMethod): string {
    return this.methods.find((item) => item.value === method)?.label ?? 'Unknown';
  }

  protected paymentStatusLabel(status: PaymentStatus): string {
    switch (status) {
      case PaymentStatus.Pending: return 'Pending review';
      case PaymentStatus.Confirmed: return 'Confirmed';
      case PaymentStatus.Rejected: return 'Rejected';
      case PaymentStatus.Reversed: return 'Reversed';
      default: return 'Unknown';
    }
  }

  protected toggleDetails(id: string): void {
    this.expandedPaymentId.update((current) => current === id ? null : id);
  }

  protected pageChanged(page: number): void {
    this.page.set(page);
  }

  protected submitCreate(form: NgForm): void {
    this.createError.set('');
    this.successMessage.set('');
    if (form.invalid || !this.canRecord()) return;
    const amount = this.createAmount.trim();
    const amountParts = /^(\d+)(?:\.(\d{1,4}))?$/.exec(amount);
    const significantWholeAmount = amountParts?.[1].replace(/^0+/, '') ?? '';
    if (!amountParts || !/[1-9]/.test(amount) || significantWholeAmount.length > 14) {
      this.createError.set('Enter an amount greater than zero with at most four decimal places.');
      return;
    }

    const optionalUuid = (value: string): string | null => value.trim() || null;
    const customerId = optionalUuid(this.createCustomerId);
    const depositAccountId = optionalUuid(this.createDepositAccountId);
    const uuidPattern = /^[0-9a-f]{8}-[0-9a-f]{4}-[1-8][0-9a-f]{3}-[89ab][0-9a-f]{3}-[0-9a-f]{12}$/i;
    if ((customerId && !uuidPattern.test(customerId)) ||
        (depositAccountId && !uuidPattern.test(depositAccountId))) {
      this.createError.set('Customer and deposit account references must be valid IDs.');
      return;
    }

    const requestBody = {
      customerId,
      depositAccountId,
      method: this.createMethod,
      amount,
      currencyCode: this.createCurrencyCode.trim().toUpperCase(),
      providerName: this.createProviderName.trim() || null,
      providerReference: this.createProviderReference.trim() || null,
      notes: this.createNotes.trim() || null,
    };
    const fingerprint = JSON.stringify(requestBody);
    if (this.idempotencyFingerprint !== fingerprint) {
      const newKey = globalThis.crypto?.randomUUID?.();
      if (!newKey) {
        this.createError.set('This browser cannot create a safe idempotency key. Please update your browser.');
        return;
      }
      this.idempotencyKey = newKey;
      this.idempotencyFingerprint = fingerprint;
    }

    const idempotencyKey = this.idempotencyKey;
    if (!idempotencyKey) {
      this.createError.set('A safe idempotency key could not be created. Please try again.');
      return;
    }
    const request: CreatePaymentRequest = {
      ...requestBody,
      idempotencyKey,
    };
    this.isCreating.set(true);
    this.api.create(request)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isCreating.set(false)),
      )
      .subscribe({
        next: () => {
          this.successMessage.set('Payment record created as pending. No provider request or ledger posting was performed.');
          this.showCreateForm.set(false);
          this.resetCreateForm(form);
          this.page.set(1);
          this.refreshVersion.update((version) => version + 1);
        },
        error: (error: unknown) => this.createError.set(this.errorMessage(error)),
      });
  }

  protected async confirmPayment(payment: PaymentTransaction): Promise<void> {
    const notes = await this.feedback.requestText(
      'Confirm payment record?',
      'This records a staff confirmation only; it does not verify a provider callback or post to the ledger.',
      'Confirmation notes',
      'Optional evidence or notes',
      'Confirm record',
      false,
    );
    if (notes === null) return;
    this.updatePayment(
      payment.id,
      this.api.confirm(payment.id, notes || null),
      'Payment record confirmed.',
    );
  }

  protected async rejectPayment(payment: PaymentTransaction): Promise<void> {
    const reason = await this.feedback.requestReason(
      'Reject payment record?',
      'Enter why this pending payment record is being rejected.',
    );
    if (reason === null) return;
    this.updatePayment(payment.id, this.api.reject(payment.id, reason), 'Payment record rejected.');
  }

  protected async reconcilePayment(payment: PaymentTransaction): Promise<void> {
    const reference = await this.feedback.requestText(
      'Reconcile payment record?',
      'Reconciliation records a manual reference; it does not fetch or verify a provider statement.',
      'Reconciliation reference',
      'Statement or settlement reference',
      'Reconcile record',
      true,
    );
    if (reference === null) return;
    this.updatePayment(
      payment.id,
      this.api.reconcile(payment.id, reference),
      'Payment record reconciled.',
    );
  }

  protected canResolve(payment: PaymentTransaction): boolean {
    return payment.status === PaymentStatus.Pending &&
      payment.requestedById !== this.auth.currentUser()?.id;
  }

  protected isCurrentUserRequester(payment: PaymentTransaction): boolean {
    return payment.requestedById === this.auth.currentUser()?.id;
  }

  private updatePayment(
    id: string,
    request: Observable<PaymentTransaction>,
    message: string,
  ): void {
    if (this.activeAction()) return;
    this.pageError.set('');
    this.successMessage.set('');
    this.activeAction.set(id);
    request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.activeAction.set(null)),
      )
      .subscribe({
        next: (updated) => {
          this.payments.update((items) => items.map((item) => item.id === id ? updated : item));
          this.successMessage.set(message);
          this.refreshVersion.update((version) => version + 1);
        },
        error: (error: unknown) => this.pageError.set(this.errorMessage(error)),
      });
  }

  private resetCreateForm(form: NgForm): void {
    this.createCustomerId = '';
    this.createDepositAccountId = '';
    this.createMethod = PaymentMethod.Cash;
    this.createAmount = '';
    this.createCurrencyCode = '';
    this.createProviderName = '';
    this.createProviderReference = '';
    this.createNotes = '';
    this.idempotencyFingerprint = null;
    this.idempotencyKey = null;
    form.resetForm({
      customerId: '',
      depositAccountId: '',
      method: PaymentMethod.Cash,
      amount: '',
      currencyCode: '',
      providerName: '',
      providerReference: '',
      notes: '',
    });
  }

  private errorMessage(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (typeof error.error === 'string' && error.error.trim()) return error.error;
      if (typeof error.error?.detail === 'string') return error.error.detail;
    }
    return 'The payment request could not be completed. Please try again.';
  }

  protected createCustomerId = '';
  protected createDepositAccountId = '';
  protected createMethod = PaymentMethod.Cash;
  protected createAmount = '';
  protected createCurrencyCode = '';
  protected createProviderName = '';
  protected createProviderReference = '';
  protected createNotes = '';

  constructor() {
    effect(() => {
      const organizationId = this.auth.activeOrganizationId();
      const canRead = this.canRead();
      const page = this.page();
      this.refreshVersion();
      const generation = ++this.requestGeneration;

      if (!organizationId || !canRead) {
        this.payments.set([]);
        this.totalCount.set(0);
        this.isLoading.set(false);
        this.pageError.set('');
        return;
      }

      this.isLoading.set(true);
      this.pageError.set('');
      this.api.listPage(page, this.pageSize)
        .pipe(
          takeUntilDestroyed(this.destroyRef),
          finalize(() => {
            if (generation === this.requestGeneration) this.isLoading.set(false);
          }),
        )
        .subscribe({
          next: (response) => {
            if (generation !== this.requestGeneration) return;
            this.payments.set(response.items);
            this.totalCount.set(response.totalCount);
          },
          error: (error: unknown) => {
            if (generation === this.requestGeneration) this.pageError.set(this.errorMessage(error));
          },
        });
    });
  }
}
