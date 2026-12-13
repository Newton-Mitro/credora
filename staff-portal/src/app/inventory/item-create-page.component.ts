import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { SelectFieldComponent, SelectFieldOption } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { InventoryApiService, InventoryValuationMethod } from './inventory-api.service';

@Component({
  selector: 'app-item-create-page',
  imports: [FormsModule, RouterLink, SelectFieldComponent, TextFieldComponent],
  templateUrl: './item-create-page.component.html',
})
export class ItemCreatePageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(InventoryApiService);
  private readonly router = inject(Router);
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly canManage = signal(
    this.auth.hasActiveOrganizationPermission('inventory.manage'),
  );
  protected readonly valuationMethods: readonly SelectFieldOption[] = [
    { value: InventoryValuationMethod.WeightedAverage, label: 'Weighted average' },
    { value: InventoryValuationMethod.FirstInFirstOut, label: 'First in, first out' },
  ];
  protected draft = {
    code: '',
    name: '',
    unitCode: '',
    valuationMethod: InventoryValuationMethod.WeightedAverage,
    unitCost: '0',
    reorderLevel: '0',
  };

  protected create(form: NgForm): void {
    if (form.invalid || !this.canManage() || this.saving()) {
      form.control.markAllAsTouched();
      return;
    }

    this.error.set(null);
    this.saving.set(true);
    this.api.createItem({ ...this.draft }).pipe(finalize(() => this.saving.set(false))).subscribe({
      next: () => this.router.navigate(['/inventory/items'], {
        state: { successMessage: 'Inventory item created.' },
      }),
      error: (error: unknown) => this.error.set(this.describeError(error)),
    });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse && typeof error.error === 'string') {
      return error.error;
    }
    return 'Inventory item could not be created.';
  }
}
