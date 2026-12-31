import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export interface Supplier {
  id: string;
  code: string;
  name: string;
  contactName: string | null;
  phone: string | null;
  email: string | null;
  address: string | null;
  isActive: boolean;
}

export interface StockLocation {
  id: string;
  code: string;
  name: string;
  address: string | null;
  isActive: boolean;
}

export enum InventoryValuationMethod {
  WeightedAverage = 0,
  FirstInFirstOut = 1,
}

export interface InventoryItem {
  id: string;
  code: string;
  name: string;
  unitCode: string;
  valuationMethod: InventoryValuationMethod;
  unitCost: string;
  reorderLevel: string;
  isActive: boolean;
}

export enum InventoryStockMovementType {
  SupplierReceipt = 0,
  Issue = 1,
  Transfer = 2,
  AdjustmentIncrease = 3,
  AdjustmentDecrease = 4,
  SupplierReturn = 5,
  CustomerReturn = 6,
}

export enum InventoryStockMovementStatus {
  PendingApproval = 0,
  Posted = 1,
  Rejected = 2,
}

export enum InventoryPurchaseOrderStatus {
  PendingApproval = 0,
  Approved = 1,
  Rejected = 2,
}

export interface InventoryPurchaseOrderLine {
  id: string;
  inventoryItemId: string;
  itemCode: string;
  itemName: string;
  unitCode: string;
  orderedQuantity: string;
  unitPrice: string;
  lineAmount: string;
  pendingReceiptQuantity: string;
  receivedQuantity: string;
  remainingQuantity: string;
}

export interface InventoryPurchaseOrder {
  id: string;
  supplierId: string;
  supplierCode: string;
  supplierName: string;
  reference: string;
  notes: string | null;
  status: InventoryPurchaseOrderStatus;
  requestedById: string;
  requestedAt: string;
  resolvedAt: string | null;
  resolvedById: string | null;
  rejectionReason: string | null;
  revision: number;
  lines: InventoryPurchaseOrderLine[];
}

export interface OpenInventoryPurchaseOrderLine {
  purchaseOrderLineId: string;
  purchaseOrderId: string;
  purchaseOrderReference: string;
  supplierId: string;
  supplierName: string;
  inventoryItemId: string;
  itemCode: string;
  itemName: string;
  unitCode: string;
  remainingQuantity: string;
}

export interface CreateInventoryPurchaseOrderRequest {
  supplierId: string;
  idempotencyKey: string;
  lines: { inventoryItemId: string; quantity: string; unitPrice: string }[];
  notes: string | null;
}

export interface InventoryStockMovement {
  id: string;
  inventoryItemId: string;
  itemCode: string;
  itemName: string;
  unitCode: string;
  type: InventoryStockMovementType;
  sourceLocationId: string | null;
  sourceLocationName: string | null;
  destinationLocationId: string | null;
  destinationLocationName: string | null;
  supplierId: string | null;
  supplierName: string | null;
  purchaseOrderLineId: string | null;
  purchaseOrderReference: string | null;
  quantity: string;
  reference: string;
  externalReference: string | null;
  notes: string | null;
  status: InventoryStockMovementStatus;
  requestedById: string;
  requestedAt: string;
  resolvedAt: string | null;
  resolvedById: string | null;
  resolvedByDisplayName: string | null;
  rejectionReason: string | null;
  revision: number;
  unitCost: string;
  valuationAmount: string;
}

export interface InventoryStockBalance {
  inventoryItemId: string;
  itemCode: string;
  itemName: string;
  unitCode: string;
  stockLocationId: string;
  locationCode: string;
  locationName: string;
  quantity: string;
}

export interface CreateInventoryStockMovementRequest {
  inventoryItemId: string;
  type: InventoryStockMovementType;
  sourceLocationId: string | null;
  destinationLocationId: string | null;
  supplierId: string | null;
  quantity: string;
  idempotencyKey: string;
  externalReference: string | null;
  notes: string | null;
  purchaseOrderLineId: string | null;
}

@Injectable({ providedIn: 'root' })
export class InventoryApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/inventory';

  suppliers(): Observable<Supplier[]> {
    return this.http.get<Supplier[]>(`${this.baseUrl}/suppliers`);
  }

  createSupplier(payload: {
    code: string;
    name: string;
    contactName: string | null;
    phone: string | null;
    email: string | null;
    address: string | null;
  }): Observable<Supplier> {
    return this.http.post<Supplier>(`${this.baseUrl}/suppliers`, payload);
  }

  locations(): Observable<StockLocation[]> {
    return this.http.get<StockLocation[]>(`${this.baseUrl}/locations`);
  }

  createLocation(payload: { code: string; name: string; address: string | null }): Observable<StockLocation> {
    return this.http.post<StockLocation>(`${this.baseUrl}/locations`, payload);
  }

  items(): Observable<InventoryItem[]> {
    return this.http.get<InventoryItem[]>(`${this.baseUrl}/items`);
  }

  createItem(payload: {
    code: string;
    name: string;
    unitCode: string;
    valuationMethod: InventoryValuationMethod;
    unitCost: string;
    reorderLevel: string;
  }): Observable<InventoryItem> {
    return this.http.post<InventoryItem>(`${this.baseUrl}/items`, payload);
  }

  stockMovements(page: number, pageSize: number): Observable<PagedResult<InventoryStockMovement>> {
    return this.http.get<PagedResult<InventoryStockMovement>>(`${this.baseUrl}/stock-movements/paged`, {
      params: { page, pageSize },
    });
  }

  stockBalances(page: number, pageSize: number): Observable<PagedResult<InventoryStockBalance>> {
    return this.http.get<PagedResult<InventoryStockBalance>>(`${this.baseUrl}/stock-balances/paged`, {
      params: { page, pageSize },
    });
  }

  purchaseOrders(page: number, pageSize: number): Observable<PagedResult<InventoryPurchaseOrder>> {
    return this.http.get<PagedResult<InventoryPurchaseOrder>>(`${this.baseUrl}/purchase-orders/paged`, {
      params: { page, pageSize },
    });
  }

  openPurchaseOrderLines(
    page: number,
    pageSize: number,
  ): Observable<PagedResult<OpenInventoryPurchaseOrderLine>> {
    return this.http.get<PagedResult<OpenInventoryPurchaseOrderLine>>(
      `${this.baseUrl}/purchase-order-lines/open/paged`,
      { params: { page, pageSize } },
    );
  }

  createPurchaseOrder(request: CreateInventoryPurchaseOrderRequest): Observable<InventoryPurchaseOrder> {
    return this.http.post<InventoryPurchaseOrder>(`${this.baseUrl}/purchase-orders`, request);
  }

  approvePurchaseOrder(id: string): Observable<InventoryPurchaseOrder> {
    return this.http.post<InventoryPurchaseOrder>(`${this.baseUrl}/purchase-orders/${id}/approve`, {});
  }

  rejectPurchaseOrder(id: string, reason: string): Observable<InventoryPurchaseOrder> {
    return this.http.post<InventoryPurchaseOrder>(`${this.baseUrl}/purchase-orders/${id}/reject`, { reason });
  }

  createStockMovement(request: CreateInventoryStockMovementRequest): Observable<InventoryStockMovement> {
    return this.http.post<InventoryStockMovement>(`${this.baseUrl}/stock-movements`, request);
  }

  approveStockMovement(id: string): Observable<InventoryStockMovement> {
    return this.http.post<InventoryStockMovement>(`${this.baseUrl}/stock-movements/${id}/approve`, {});
  }

  rejectStockMovement(id: string, reason: string): Observable<InventoryStockMovement> {
    return this.http.post<InventoryStockMovement>(`${this.baseUrl}/stock-movements/${id}/reject`, { reason });
  }
}
