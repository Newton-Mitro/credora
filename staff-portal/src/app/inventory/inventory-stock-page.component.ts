import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, DestroyRef, effect, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormsModule, NgForm } from '@angular/forms';
import { forkJoin, finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { AppIconComponent } from '../shared/app-icon.component';
import { IdentifierDisplayComponent } from '../shared/identifier-display.component';
import { compactIdentifier } from '../shared/identifier-utils';
import { SelectFieldComponent, SelectFieldOption } from '../shared/forms/select-field.component';
import { TextareaFieldComponent } from '../shared/forms/textarea-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { PaginationComponent } from '../shared/pagination.component';
import { UserFeedbackService } from '../shared/user-feedback.service';
import {
  CreateInventoryStockMovementRequest,
  InventoryApiService,
  InventoryItem,
  InventoryStockBalance,
  InventoryStockMovement,
  InventoryStockMovementStatus,
  InventoryStockMovementType,
  OpenInventoryPurchaseOrderLine,
  StockLocation,
  Supplier,
} from './inventory-api.service';

@Component({
  selector: 'app-inventory-stock-page',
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
  templateUrl: './inventory-stock-page.component.html',
})
export class InventoryStockPageComponent {
  protected readonly auth = inject(AuthService);
  private readonly destroyRef = inject(DestroyRef);
  private readonly api = inject(InventoryApiService);
  private readonly feedback = inject(UserFeedbackService);
  private requestGeneration = 0;
  private readonly refreshVersion = signal(0);
  private idempotencyFingerprint: string | null = null;
  private idempotencyKey: string | null = null;

  protected readonly pageSize = DEFAULT_PAGE_SIZE;
  protected readonly balancePage = signal(1);
  protected readonly movementPage = signal(1);
  protected readonly balanceCount = signal(0);
  protected readonly movementCount = signal(0);
  protected readonly balances = signal<InventoryStockBalance[]>([]);
  protected readonly movements = signal<InventoryStockMovement[]>([]);
  protected readonly items = signal<InventoryItem[]>([]);
  protected readonly locations = signal<StockLocation[]>([]);
  protected readonly suppliers = signal<Supplier[]>([]);
  protected readonly openPurchaseOrderLines = signal<OpenInventoryPurchaseOrderLine[]>([]);
  protected readonly isLoading = signal(false);
  protected readonly isSaving = signal(false);
  protected readonly activeAction = signal<string | null>(null);
  protected readonly errorMessage = signal('');
  protected readonly createError = signal('');
  protected readonly successMessage = signal('');
  protected readonly loadError = signal('');
  protected readonly showForm = signal(false);
  protected readonly InventoryStockMovementType = InventoryStockMovementType;
  protected readonly InventoryStockMovementStatus = InventoryStockMovementStatus;
  protected readonly movementTypes: readonly SelectFieldOption[] = [
    { value: InventoryStockMovementType.SupplierReceipt, label: 'Supplier receipt' },
    { value: InventoryStockMovementType.Issue, label: 'Issue' },
    { value: InventoryStockMovementType.Transfer, label: 'Transfer' },
    { value: InventoryStockMovementType.AdjustmentIncrease, label: 'Adjustment increase' },
    { value: InventoryStockMovementType.AdjustmentDecrease, label: 'Adjustment decrease' },
    { value: InventoryStockMovementType.SupplierReturn, label: 'Supplier return' },
    { value: InventoryStockMovementType.CustomerReturn, label: 'Customer return' },
  ];
  protected readonly purchaseOrderLineOptions = computed<SelectFieldOption[]>(() => [
    { value: '', label: 'Direct receipt without purchase order' },
    ...this.openPurchaseOrderLines().map((line) => ({
      value: line.purchaseOrderLineId,
      label: `${compactIdentifier(line.purchaseOrderReference)} · ${line.itemCode} · ${line.remainingQuantity} ${line.unitCode} remaining`,
    })),
  ]);
  protected readonly inventoryItemOptions = computed<SelectFieldOption[]>(() =>
    this.items().map((item) => ({
      value: item.id,
      label: `${item.code} · ${item.name} (${item.unitCode})`,
    })),
  );
  protected readonly locationOptions = computed<SelectFieldOption[]>(() =>
    this.locations().map((location) => ({
      value: location.id,
      label: `${location.code} · ${location.name}`,
    })),
  );
  protected readonly supplierOptions = computed<SelectFieldOption[]>(() =>
    this.suppliers().map((supplier) => ({
      value: supplier.id,
      label: `${supplier.code} · ${supplier.name}`,
    })),
  );

  protected readonly canRecord = computed(() =>
    this.auth.hasActiveOrganizationPermission('inventory.manage') ||
      this.auth.hasActiveOrganizationPermission('inventory.stock-movements.record'),
  );
  protected readonly canApprove = computed(() =>
    this.auth.hasActiveOrganizationPermission('inventory.manage') ||
      this.auth.hasActiveOrganizationPermission('inventory.stock-movements.approve'),
  );
  protected readonly canRead = computed(() =>
    this.canRecord() || this.canApprove() ||
      this.auth.hasActiveOrganizationPermission('inventory.read'),
  );
  protected readonly hasActiveOrganization = computed(() => !!this.auth.activeOrganizationId());

  protected isSourceRequired(type: InventoryStockMovementType): boolean {
    return [
      InventoryStockMovementType.Issue,
      InventoryStockMovementType.Transfer,
      InventoryStockMovementType.AdjustmentDecrease,
      InventoryStockMovementType.SupplierReturn,
    ].includes(type);
  }

  protected isDestinationRequired(type: InventoryStockMovementType): boolean {
    return [
      InventoryStockMovementType.SupplierReceipt,
      InventoryStockMovementType.Transfer,
      InventoryStockMovementType.AdjustmentIncrease,
      InventoryStockMovementType.CustomerReturn,
    ].includes(type);
  }

  protected isSupplierRequired(type: InventoryStockMovementType): boolean {
    return type === InventoryStockMovementType.SupplierReceipt ||
      type === InventoryStockMovementType.SupplierReturn;
  }

  protected requiresReason(type: InventoryStockMovementType): boolean {
    return type === InventoryStockMovementType.AdjustmentIncrease ||
      type === InventoryStockMovementType.AdjustmentDecrease;
  }

  protected movementTypeLabel(type: InventoryStockMovementType): string {
    return this.movementTypes.find((movement) => movement.value === type)?.label ?? 'Unknown';
  }

  protected movementStatusLabel(status: InventoryStockMovementStatus): string {
    switch (status) {
      case InventoryStockMovementStatus.PendingApproval: return 'Pending approval';
      case InventoryStockMovementStatus.Posted: return 'Posted';
      case InventoryStockMovementStatus.Rejected: return 'Rejected';
      default: return 'Unknown';
    }
  }

  protected balancePageChanged(page: number): void {
    this.balancePage.set(page);
  }

  protected movementPageChanged(page: number): void {
    this.movementPage.set(page);
  }

  protected movementTypeChanged(type: InventoryStockMovementType): void {
    if (type !== InventoryStockMovementType.SupplierReceipt) this.purchaseOrderLineId = '';
  }

  protected purchaseOrderLineChanged(lineId: string): void {
    this.purchaseOrderLineId = lineId;
    const line = this.openPurchaseOrderLines().find((candidate) =>
      candidate.purchaseOrderLineId === lineId,
    );
    if (!line) return;
    this.inventoryItemId = line.inventoryItemId;
    this.supplierId = line.supplierId;
    this.quantity = line.remainingQuantity;
  }

  protected retryLoad(): void {
    this.refreshVersion.update((version) => version + 1);
  }

  protected async approveMovement(movement: InventoryStockMovement): Promise<void> {
    if (!this.canApprove()) return;
    const confirmed = await this.feedback.confirm(
      'Approve stock movement?',
      'This posts the quantity change to the stock ledger. No inventory value or accounting entry will be created.',
      'Approve movement',
    );
    if (!confirmed) return;
    this.updateMovement(movement.id, this.api.approveStockMovement(movement.id), 'Stock movement posted.');
  }

  protected async rejectMovement(movement: InventoryStockMovement): Promise<void> {
    if (!this.canApprove()) return;
    const reason = await this.feedback.requestReason(
      'Reject stock movement?',
      'Enter why this pending stock movement is being rejected.',
    );
    if (reason === null) return;
    this.updateMovement(
      movement.id,
      this.api.rejectStockMovement(movement.id, reason),
      'Stock movement rejected.',
    );
  }

  protected submitCreate(form: NgForm): void {
    this.createError.set('');
    this.successMessage.set('');
    if (form.invalid || !this.canRecord()) return;

    const quantity = this.quantity.trim();
    const parsedQuantity = Number(quantity);
    if (!Number.isFinite(parsedQuantity) || parsedQuantity <= 0 ||
        !/^[0-9]+(?:\.[0-9]{1,4})?$/.test(quantity)) {
      this.createError.set('Enter a positive quantity with at most four decimal places.');
      return;
    }
    if (this.sourceLocationId && this.sourceLocationId === this.destinationLocationId) {
      this.createError.set('A transfer must use different source and destination locations.');
      return;
    }

    const requestBody = {
      inventoryItemId: this.inventoryItemId,
      type: this.movementType,
      sourceLocationId: this.isSourceRequired(this.movementType) ? this.sourceLocationId : null,
      destinationLocationId: this.isDestinationRequired(this.movementType) ? this.destinationLocationId : null,
      supplierId: this.isSupplierRequired(this.movementType) ? this.supplierId : null,
      purchaseOrderLineId: this.purchaseOrderLineId || null,
      quantity,
      externalReference: this.externalReference.trim() || null,
      notes: this.notes.trim() || null,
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
    const request: CreateInventoryStockMovementRequest = { ...requestBody, idempotencyKey };
    this.isSaving.set(true);
    this.api.createStockMovement(request)
      .pipe(
        takeUntilDestroyed(this.destroyRef),
        finalize(() => this.isSaving.set(false)),
      )
      .subscribe({
        next: () => {
          this.successMessage.set('Movement request created and sent for independent approval.');
          this.showForm.set(false);
          this.resetForm(form);
          this.movementPage.set(1);
          this.refreshVersion.update((version) => version + 1);
        },
        error: (error: unknown) => this.createError.set(this.describeError(error)),
      });
  }

  protected isRequester(movement: InventoryStockMovement): boolean {
    return movement.requestedById === this.auth.currentUser()?.id;
  }

  private updateMovement(
    id: string,
    request: ReturnType<InventoryApiService['approveStockMovement']>,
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
    this.inventoryItemId = '';
    this.sourceLocationId = '';
    this.destinationLocationId = '';
    this.supplierId = '';
    this.purchaseOrderLineId = '';
    this.movementType = InventoryStockMovementType.SupplierReceipt;
    this.quantity = '';
    this.externalReference = '';
    this.notes = '';
    this.idempotencyFingerprint = null;
    this.idempotencyKey = null;
    form.resetForm({
      inventoryItemId: '',
      sourceLocationId: '',
      destinationLocationId: '',
      supplierId: '',
      purchaseOrderLineId: '',
      movementType: InventoryStockMovementType.SupplierReceipt,
      quantity: '',
      externalReference: '',
      notes: '',
    });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (typeof error.error === 'string' && error.error.trim()) return error.error;
      if (typeof error.error?.detail === 'string') return error.error.detail;
    }
    return 'The stock movement request could not be completed. Please try again.';
  }

  protected inventoryItemId = '';
  protected sourceLocationId = '';
  protected destinationLocationId = '';
  protected supplierId = '';
  protected purchaseOrderLineId = '';
  protected movementType = InventoryStockMovementType.SupplierReceipt;
  protected quantity = '';
  protected externalReference = '';
  protected notes = '';

  constructor() {
    effect(() => {
      const organizationId = this.auth.activeOrganizationId();
      const canRead = this.canRead();
      const movementPage = this.movementPage();
      const balancePage = this.balancePage();
      this.refreshVersion();
      const generation = ++this.requestGeneration;

      if (!organizationId || !canRead) {
        this.balances.set([]);
        this.movements.set([]);
        this.balanceCount.set(0);
        this.movementCount.set(0);
        this.items.set([]);
        this.locations.set([]);
        this.suppliers.set([]);
        this.openPurchaseOrderLines.set([]);
        this.isLoading.set(false);
        this.loadError.set('');
        return;
      }

      this.isLoading.set(true);
      this.loadError.set('');
      this.errorMessage.set('');
      forkJoin({
        balances: this.api.stockBalances(balancePage, this.pageSize),
        movements: this.api.stockMovements(movementPage, this.pageSize),
        items: this.api.items(),
        locations: this.api.locations(),
        suppliers: this.api.suppliers(),
        openPurchaseOrderLines: this.api.openPurchaseOrderLines(1, 100),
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
            this.balances.set(response.balances.items);
            this.balanceCount.set(response.balances.totalCount);
            this.movements.set(response.movements.items);
            this.movementCount.set(response.movements.totalCount);
            this.items.set(response.items.filter((item) => item.isActive));
            this.locations.set(response.locations.filter((location) => location.isActive));
            this.suppliers.set(response.suppliers.filter((supplier) => supplier.isActive));
            this.openPurchaseOrderLines.set(response.openPurchaseOrderLines.items);
          },
          error: (error: unknown) => {
            if (generation === this.requestGeneration) this.loadError.set(this.describeError(error));
          },
        });
    });
  }
}
