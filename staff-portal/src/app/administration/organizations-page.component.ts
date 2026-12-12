import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { PaginationComponent } from '../shared/pagination.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import {
  CreateOrganizationPayload,
  InvitationsApiService,
  OrganizationSummary,
} from '../invitations/invitations-api.service';

@Component({
  selector: 'app-organizations-page',
  imports: [FormsModule, RouterLink, PaginationComponent, TextFieldComponent],
  templateUrl: './organizations-page.component.html',
})
export class OrganizationsPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(InvitationsApiService);
  private readonly router = inject(Router);
  protected readonly isAdministrator = signal(this.auth.currentUser()?.isPlatformAdministrator ?? false);
  protected readonly organizations = signal<OrganizationSummary[]>([]);
  protected readonly page = signal(1);
  protected readonly pageSize = DEFAULT_PAGE_SIZE;
  protected readonly totalCount = signal(0);
  protected readonly loading = signal(true);
  protected readonly creating = signal(false);
  protected readonly savingSeatLimitFor = signal<string | null>(null);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);
  protected draft = {
    code: '',
    name: '',
    registrationNumber: '',
    address: '',
    phone: '',
    email: '',
    currencyCode: 'USD',
    staffSeatLimit: 10,
  };

  constructor() {
    if (this.isAdministrator()) this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.errorMessage.set(null);
    this.api.listOrganizationsPage(this.page(), this.pageSize).pipe(finalize(() => this.loading.set(false))).subscribe({
      next: (result) => {
        this.organizations.set(result.items);
        this.totalCount.set(result.totalCount);
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected changePage(page: number): void {
    this.page.set(page);
    this.load();
  }

  protected create(form: NgForm): void {
    if (form.invalid || this.creating()) {
      form.control.markAllAsTouched();
      return;
    }
    const payload: CreateOrganizationPayload = {
      code: this.draft.code.trim().toUpperCase(),
      name: this.draft.name.trim(),
      registrationNumber: this.optional(this.draft.registrationNumber),
      address: this.optional(this.draft.address),
      phone: this.optional(this.draft.phone),
      email: this.optional(this.draft.email),
      currencyCode: this.draft.currencyCode.trim().toUpperCase(),
      staffSeatLimit: this.draft.staffSeatLimit,
    };
    this.creating.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.api.createOrganization(payload).pipe(finalize(() => this.creating.set(false))).subscribe({
      next: (organization) => {
        this.organizations.update((items) => [...items, organization].sort((a, b) => a.name.localeCompare(b.name)));
        this.draft = this.emptyDraft();
        form.resetForm(this.draft);
        void this.router.navigateByUrl('/admin/organizations/index');
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected updateStaffSeatLimit(organization: OrganizationSummary): void {
    if (
      !Number.isInteger(organization.staffSeatLimit) ||
      organization.staffSeatLimit < 1 ||
      this.savingSeatLimitFor()
    ) {
      return;
    }

    this.savingSeatLimitFor.set(organization.id);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.api.updateOrganizationStaffSeatLimit(organization.id, organization.staffSeatLimit)
      .pipe(finalize(() => this.savingSeatLimitFor.set(null)))
      .subscribe({
        next: (capacity) => {
          organization.staffSeatLimit = capacity.staffSeatLimit;
          this.successMessage.set(`Staff seat limit updated for ${organization.name}.`);
        },
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
  }

  private optional(value: string): string | null {
    return value.trim() || null;
  }

  private emptyDraft() {
    return {
      code: '',
      name: '',
      registrationNumber: '',
      address: '',
      phone: '',
      email: '',
      currencyCode: 'USD',
      staffSeatLimit: 10,
    };
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 409) return 'An organization with this code already exists.';
      if (error.status === 403) return 'Platform administrator permission is required.';
      return typeof error.error === 'string' ? error.error : 'The organization request could not be completed.';
    }
    return 'The organization request could not be completed.';
  }
}
