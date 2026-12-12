import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import {
  InventoryApiService,
  InventoryItem,
  InventoryValuationMethod,
  StockLocation,
  Supplier,
} from './inventory-api.service';

@Component({
  selector: 'app-inventory-page',
  imports: [FormsModule, SelectFieldComponent, TextFieldComponent],
  templateUrl: './inventory-page.component.html',
})
export class InventoryPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(InventoryApiService);
  private readonly route = inject(ActivatedRoute);
  protected readonly activeSection = signal<'suppliers' | 'locations' | 'items'>('suppliers');
  protected readonly suppliers = signal<Supplier[]>([]);
  protected readonly locations = signal<StockLocation[]>([]);
  protected readonly items = signal<InventoryItem[]>([]);
  protected readonly isLoading = signal(false);
  protected readonly isSaving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly success = signal<string | null>(null);
  protected readonly canManage = computed(() =>
    this.auth.hasActiveOrganizationPermission('inventory.manage'),
  );
  protected readonly canRead = computed(() =>
    this.canManage() || this.auth.hasActiveOrganizationPermission('inventory.read'),
  );
  protected supplierDraft = { code: '', name: '', contactName: '', phone: '', email: '', address: '' };
  protected locationDraft = { code: '', name: '', address: '' };
  protected itemDraft = {
    code: '',
    name: '',
    unitCode: '',
    valuationMethod: InventoryValuationMethod.WeightedAverage,
    unitCost: '0',
    reorderLevel: '0',
  };
  protected readonly valuationMethods = [
    { value: InventoryValuationMethod.WeightedAverage, label: 'Weighted average' },
    { value: InventoryValuationMethod.FirstInFirstOut, label: 'First in, first out' },
  ];

  constructor() {
    const section = this.route.snapshot.data['section'];
    if (section === 'locations' || section === 'items') {
      this.activeSection.set(section);
    }
    effect(() => {
      const organizationId = this.auth.activeOrganizationId();
      if (organizationId && this.canRead()) this.loadSection();
      else {
        this.suppliers.set([]);
        this.locations.set([]);
        this.items.set([]);
      }
    });
  }

  protected saveSupplier(): void {
    if (!this.canManage() || this.isSaving()) return;
    this.clearMessages();
    this.isSaving.set(true);
    this.api.createSupplier({
      ...this.supplierDraft,
      contactName: this.supplierDraft.contactName || null,
      phone: this.supplierDraft.phone || null,
      email: this.supplierDraft.email || null,
      address: this.supplierDraft.address || null,
    }).pipe(finalize(() => this.isSaving.set(false))).subscribe({
      next: (supplier) => {
        this.suppliers.update((items) => [...items, supplier].sort((a, b) => a.name.localeCompare(b.name)));
        this.supplierDraft = { code: '', name: '', contactName: '', phone: '', email: '', address: '' };
        this.success.set('Supplier created.');
      },
      error: (error) => this.error.set(this.describeError(error)),
    });
  }

  protected saveLocation(): void {
    if (!this.canManage() || this.isSaving()) return;
    this.clearMessages();
    this.isSaving.set(true);
    this.api.createLocation({
      code: this.locationDraft.code,
      name: this.locationDraft.name,
      address: this.locationDraft.address || null,
    }).pipe(finalize(() => this.isSaving.set(false))).subscribe({
      next: (location) => {
        this.locations.update((items) => [...items, location].sort((a, b) => a.name.localeCompare(b.name)));
        this.locationDraft = { code: '', name: '', address: '' };
        this.success.set('Stock location created.');
      },
      error: (error) => this.error.set(this.describeError(error)),
    });
  }

  protected saveItem(): void {
    if (!this.canManage() || this.isSaving()) return;
    this.clearMessages();
    this.isSaving.set(true);
    this.api.createItem({ ...this.itemDraft }).pipe(finalize(() => this.isSaving.set(false))).subscribe({
      next: (item) => {
        this.items.update((items) => [...items, item].sort((a, b) => a.name.localeCompare(b.name)));
        this.itemDraft = {
          code: '',
          name: '',
          unitCode: '',
          valuationMethod: InventoryValuationMethod.WeightedAverage,
          unitCost: '0',
          reorderLevel: '0',
        };
        this.success.set('Inventory item created.');
      },
      error: (error) => this.error.set(this.describeError(error)),
    });
  }

  private loadSection(): void {
    this.isLoading.set(true);
    if (this.activeSection() === 'suppliers') {
      this.api.suppliers().pipe(finalize(() => this.isLoading.set(false))).subscribe({
        next: (suppliers) => this.suppliers.set(suppliers),
        error: (error) => this.error.set(this.describeError(error)),
      });
      return;
    }

    if (this.activeSection() === 'locations') {
      this.api.locations().pipe(finalize(() => this.isLoading.set(false))).subscribe({
        next: (locations) => this.locations.set(locations),
        error: (error) => this.error.set(this.describeError(error)),
      });
      return;
    }

    this.api.items().pipe(finalize(() => this.isLoading.set(false))).subscribe({
      next: (items) => this.items.set(items),
      error: (error) => this.error.set(this.describeError(error)),
    });
  }

  private clearMessages(): void {
    this.error.set(null);
    this.success.set(null);
  }

  private describeError(error: unknown): string {
    if (typeof error === 'object' && error !== null && 'error' in error) {
      const body = (error as { error?: unknown }).error;
      if (typeof body === 'string') return body;
      if (body && typeof body === 'object' && 'detail' in body) {
        const detail = (body as { detail?: unknown }).detail;
        if (typeof detail === 'string') return detail;
      }
    }
    return 'The inventory operation could not be completed.';
  }
}
