import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, effect, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule, NgForm } from '@angular/forms';
import { RouterLink } from '@angular/router';
import { forkJoin, finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { IdentifierDisplayComponent } from '../shared/identifier-display.component';
import { SelectFieldComponent, SelectFieldOption } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { PaginationComponent } from '../shared/pagination.component';
import { UserFeedbackService } from '../shared/user-feedback.service';
import {
  CreateInventoryPurchaseOrderRequest,
  InventoryApiService,
  InventoryItem,
  InventoryPurchaseOrder,
  InventoryPurchaseOrderStatus,
  Supplier,
} from './inventory-api.service';

interface PurchaseOrderFormLine {
  inventoryItemId: string;
  quantity: string;
  unitPrice: string;
}

@Component({
  selector: 'app-inventory-purchase-orders-page',
  imports: [
    DatePipe,
    FormsModule,
    IdentifierDisplayComponent,
    PaginationComponent,
    RouterLink,
    SelectFieldComponent,
    TextFieldComponent,
  ],
  templateUrl: './inventory-purchase-orders-page.component.html',
})
export class InventoryPurchaseOrdersPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(InventoryApiService);
  private readonly feedback = inject(UserFeedbackService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly refreshVersion = signal(0);
  private requestGeneration = 0;
  private idempotencyFingerprint: string | null = null;
  private idempotencyKey: string | null = null;

  protected readonly pageSize = DEFAULT_PAGE_SIZE;
  protected readonly page = signal(1);
  protected readonly orders = signal<InventoryPurchaseOrder[]>([]);
  protected readonly suppliers = signal<Supplier[]>([]);
  protected readonly items = signal<InventoryItem[]>([]);
  protected readonly totalCount = signal(0);
  protected readonly isLoading = signal(false);
  protected readonly isSaving = signal(false);
  protected readonly activeAction = signal<string | null>(null);
  protected readonly loadError = signal('');
  protected readonly formError = signal('');
  protected readonly errorMessage = signal('');
  protected readonly successMessage = signal('');
  protected readonly showForm = signal(false);
  protected readonly lines = signal<PurchaseOrderFormLine[]>([{ inventoryItemId: '', quantity: '', unitPrice: '' }]);
  protected readonly supplierOptions = computed<SelectFieldOption[]>(() =>
    this.suppliers().map((supplier) => ({
      value: supplier.id,
      label: `${supplier.code} · ${supplier.name}`,
    })),
  );
  protected readonly InventoryPurchaseOrderStatus = InventoryPurchaseOrderStatus;
  protected readonly canRecord = computed(() =>
    this.auth.hasActiveOrganizationPermission('inventory.manage') ||
      this.auth.hasActiveOrganizationPermission('inventory.purchase-orders.record'),
  );
  protected readonly canApprove = computed(() =>
    this.auth.hasActiveOrganizationPermission('inventory.manage') ||
      this.auth.hasActiveOrganizationPermission('inventory.purchase-orders.approve'),
  );
  protected readonly canRead = computed(() =>
    this.canRecord() || this.canApprove() ||
      this.auth.hasActiveOrganizationPermission('inventory.read'),
  );
  protected readonly hasActiveOrganization = computed(() => !!this.auth.activeOrganizationId());
  protected supplierId = '';
  protected notes = '';

  constructor() {
    effect(() => {
      const organizationId = this.auth.activeOrganizationId();
      const canRead = this.canRead();
      const page = this.page();
      this.refreshVersion();
      const generation = ++this.requestGeneration;

      if (!organizationId || !canRead) {
        this.orders.set([]);
        this.suppliers.set([]);
        this.items.set([]);
        this.totalCount.set(0);
        this.isLoading.set(false);
        this.loadError.set('');
        return;
      }

      this.isLoading.set(true);
      this.loadError.set('');
      this.errorMessage.set('');
      forkJoin({
        orders: this.api.purchaseOrders(page, this.pageSize),
        suppliers: this.api.suppliers(),
        items: this.api.items(),
      })
        .pipe(
          takeUntilDestroyed(this.destroyRef),
          finalize(() => {
            if (generation === this.requestGeneration) this.isLoading.set(false);
          }),
        )
        .subscribe({
          next: (response) => {
            if (generation !== this.requestGeneration) return;
            this.orders.set(response.orders.items);
            this.totalCount.set(response.orders.totalCount);
            this.suppliers.set(response.suppliers.filter((supplier) => supplier.isActive));
            this.items.set(response.items.filter((item) => item.isActive));
          },
          error: (error: unknown) => {
            if (generation === this.requestGeneration) this.loadError.set(this.describeError(error));
          },
        });
    });
  }

  protected addLine(): void {
    this.lines.update((lines) => [...lines, { inventoryItemId: '', quantity: '', unitPrice: '' }]);
  }

  protected removeLine(index: number): void {
    if (this.lines().length > 1) {
      this.lines.update((lines) => lines.filter((_, lineIndex) => lineIndex !== index));
    }
  }

  protected availableItems(lineIndex: number): InventoryItem[] {
    const selectedIds = new Set(
      this.lines()
        .filter((_, index) => index !== lineIndex)
        .map((line) => line.inventoryItemId)
        .filter(Boolean),
    );
    return this.items().filter((item) => !selectedIds.has(item.id));
  }

  protected availableItemOptions(lineIndex: number): SelectFieldOption[] {
    return this.availableItems(lineIndex).map((item) => ({
      value: item.id,
      label: `${item.code} · ${item.name} (${item.unitCode})`,
    }));
  }

  protected async approveOrder(order: InventoryPurchaseOrder): Promise<void> {
    if (!this.canApprove()) return;
    const confirmed = await this.feedback.confirm(
      'Approve purchase order?',
      'This authorizes quantity-based receiving. No price, inventory value, or accounting entry will be created.',
      'Approve order',
    );
    if (!confirmed) return;
    this.updateOrder(
      order.id,
      this.api.approvePurchaseOrder(order.id),
      'Purchase order approved.',
    );
  }

  protected async rejectOrder(order: InventoryPurchaseOrder): Promise<void> {
    if (!this.canApprove()) return;
    const reason = await this.feedback.requestReason(
      'Reject purchase order?',
      'Enter why this purchase order is being rejected.',
    );
    if (reason === null) return;
    this.updateOrder(
      order.id,
      this.api.rejectPurchaseOrder(order.id, reason),
      'Purchase order rejected.',
    );
  }

  protected submitCreate(form: NgForm): void {
    this.formError.set('');
    this.errorMessage.set('');
    this.successMessage.set('');
    if (form.invalid || !this.canRecord()) return;

    const lines = this.lines().map((line) => ({
      inventoryItemId: line.inventoryItemId,
      quantity: line.quantity.trim(),
      unitPrice: line.unitPrice.trim(),
    }));
    if (lines.some((line) =>
      !/^[0-9]+(?:\.[0-9]{1,4})?$/.test(line.quantity) ||
      !/^[0-9]+(?:\.[0-9]{1,4})?$/.test(line.unitPrice) ||
      !Number.isFinite(Number(line.quantity)) ||
      Number(line.quantity) <= 0,
    )) {
      this.formError.set('Enter a positive quantity with at most four decimal places for each line.');
      return;
    }
    if (new Set(lines.map((line) => line.inventoryItemId)).size !== lines.length) {
      this.formError.set('Each inventory item can appear only once in an order.');
      return;
    }

    const requestBody = {
      supplierId: this.supplierId,
      lines,
      notes: this.notes.trim() || null,
    };
    const fingerprint = JSON.stringify(requestBody);
    if (this.idempotencyFingerprint !== fingerprint) {
      const newKey = globalThis.crypto?.randomUUID?.();
      if (!newKey) {
        this.formError.set('This browser cannot create a safe idempotency key. Please update your browser.');
        return;
      }
      this.idempotencyKey = newKey;
      this.idempotencyFingerprint = fingerprint;
    }
    if (!this.idempotencyKey) {
      this.formError.set('A safe idempotency key could not be created. Please try again.');
      return;
    }

    const request: CreateInventoryPurchaseOrderRequest = {
      ...requestBody,
      idempotencyKey: this.idempotencyKey,
    };
    this.isSaving.set(true);
    this.api.createPurchaseOrder(request)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isSaving.set(false)),
      )
      .subscribe({
        next: () => {
          this.successMessage.set('Purchase order submitted for independent approval.');
          this.showForm.set(false);
          this.resetForm(form);
          this.page.set(1);
          this.refreshVersion.update((version) => version + 1);
        },
        error: (error: unknown) => this.formError.set(this.describeError(error)),
      });
  }

  protected retryLoad(): void {
    this.refreshVersion.update((version) => version + 1);
  }

  protected pageChanged(page: number): void {
    this.page.set(page);
  }

  protected statusLabel(order: InventoryPurchaseOrder): string {
    if (order.status === InventoryPurchaseOrderStatus.PendingApproval) return 'Pending approval';
    if (order.status === InventoryPurchaseOrderStatus.Rejected) return 'Rejected';
    return order.lines.every((line) =>
      Number(line.remainingQuantity) === 0 && Number(line.pendingReceiptQuantity) === 0,
    )
      ? 'Fully received'
      : 'Approved';
  }

  protected isRequester(order: InventoryPurchaseOrder): boolean {
    return order.requestedById === this.auth.currentUser()?.id;
  }

  private updateOrder(
    id: string,
    request: ReturnType<InventoryApiService['approvePurchaseOrder']>,
    message: string,
  ): void {
    if (this.activeAction()) return;
    this.errorMessage.set('');
    this.successMessage.set('');
    this.activeAction.set(id);
    request
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.activeAction.set(null)),
      )
      .subscribe({
        next: () => {
          this.successMessage.set(message);
          this.refreshVersion.update((version) => version + 1);
        },
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
  }

  private resetForm(form: NgForm): void {
    this.supplierId = '';
    this.notes = '';
    this.lines.set([{ inventoryItemId: '', quantity: '', unitPrice: '' }]);
    this.idempotencyFingerprint = null;
    this.idempotencyKey = null;
    form.resetForm({ supplierId: '', notes: '' });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (typeof error.error === 'string' && error.error.trim()) return error.error;
      if (typeof error.error?.detail === 'string') return error.error.detail;
    }
    return 'The purchase order request could not be completed. Please try again.';
  }
}
