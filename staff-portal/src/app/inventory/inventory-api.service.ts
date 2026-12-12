import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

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
}
