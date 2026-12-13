import { Component, computed, effect, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import {
  InventoryApiService,
  InventoryItem,
  StockLocation,
  Supplier,
} from './inventory-api.service';

@Component({
  selector: 'app-inventory-page',
  imports: [RouterLink],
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
  protected readonly error = signal<string | null>(null);
  protected readonly success = signal<string | null>(null);
  protected readonly canManage = computed(() =>
    this.auth.hasActiveOrganizationPermission('inventory.manage'),
  );
  protected readonly canRead = computed(() =>
    this.canManage() || this.auth.hasActiveOrganizationPermission('inventory.read'),
  );
  constructor() {
    const section = this.route.snapshot.data['section'];
    if (section === 'locations' || section === 'items') {
      this.activeSection.set(section);
    }
    if (section === 'suppliers' || section === 'locations' || section === 'items') {
      const successMessage = window.history.state?.successMessage;
      if (typeof successMessage === 'string') this.success.set(successMessage);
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
