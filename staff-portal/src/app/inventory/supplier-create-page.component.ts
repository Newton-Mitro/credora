import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { InventoryApiService } from './inventory-api.service';

@Component({
  selector: 'app-supplier-create-page',
  imports: [FormsModule, RouterLink, TextFieldComponent],
  templateUrl: './supplier-create-page.component.html',
})
export class SupplierCreatePageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(InventoryApiService);
  private readonly router = inject(Router);
  protected readonly saving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly canManage = signal(
    this.auth.hasActiveOrganizationPermission('inventory.manage'),
  );
  protected draft = { code: '', name: '', contactName: '', phone: '', email: '', address: '' };

  protected create(form: NgForm): void {
    if (form.invalid || !this.canManage() || this.saving()) {
      form.control.markAllAsTouched();
      return;
    }

    this.error.set(null);
    this.saving.set(true);
    this.api.createSupplier({
      ...this.draft,
      contactName: this.draft.contactName || null,
      phone: this.draft.phone || null,
      email: this.draft.email || null,
      address: this.draft.address || null,
    }).pipe(finalize(() => this.saving.set(false))).subscribe({
      next: () => this.router.navigate(['/inventory/suppliers'], {
        state: { successMessage: 'Supplier created.' },
      }),
      error: (error: unknown) => this.error.set(this.describeError(error)),
    });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse && typeof error.error === 'string') {
      return error.error;
    }
    return 'Supplier could not be created.';
  }
}
