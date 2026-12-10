import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import {
  CreateOrganizationInvitationPayload,
  CreateOrganizationRolePayload,
  InvitationsApiService,
  OrganizationRoleSummary,
  OrganizationSummary,
} from '../invitations/invitations-api.service';

@Component({
  selector: 'app-staff-access-page',
  imports: [FormsModule, RouterLink, SelectFieldComponent, TextFieldComponent],
  templateUrl: './staff-access-page.component.html',
})
export class StaffAccessPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(InvitationsApiService);
  private readonly router = inject(Router);
  protected readonly isAdministrator = signal(this.auth.currentUser()?.isPlatformAdministrator ?? false);
  protected readonly organizations = signal<OrganizationSummary[]>([]);
  protected readonly roles = signal<OrganizationRoleSummary[]>([]);
  protected readonly organizationOptions = computed(() =>
    this.organizations().map((organization) => ({
      value: organization.id,
      label: `${organization.name} (${organization.code})`,
    })),
  );
  protected readonly roleOptions = computed(() =>
    this.roles().map((role) => ({
      value: role.id,
      label: `${role.name} (${role.code})`,
    })),
  );
  protected readonly loadingOrganizations = signal(true);
  protected readonly loadingRoles = signal(false);
  protected readonly submittingInvitation = signal(false);
  protected readonly creatingRole = signal(false);
  protected readonly pageError = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);
  protected selectedOrganizationId = '';
  protected selectedRoleId = '';
  protected email = '';
  protected displayName = '';
  protected roleDraft = { code: '', name: '' };
  protected readonly rolePermissions = signal<string[]>([]);
  protected readonly permissionOptions = [
    { code: 'branches.read', label: 'Read branches' },
    { code: 'branches.manage', label: 'Manage branches' },
    { code: 'customers.read', label: 'Read customers' },
    { code: 'customers.create', label: 'Create customers' },
    { code: 'customers.verify', label: 'Review KYC' },
    { code: 'membership.read', label: 'Read membership applications' },
    { code: 'membership.apply', label: 'Create and submit applications' },
    { code: 'membership.review', label: 'Review membership eligibility' },
    { code: 'membership.share-subscriptions.record', label: 'Record membership share subscriptions (also requires membership/customer read and share-product access)' },
    { code: 'membership.share-subscriptions.approve', label: 'Approve or reject share subscriptions (maker-checker; also requires membership/customer read)' },
    { code: 'membership.final-approve', label: 'Make final membership decisions and activate members (also requires members.manage)' },
    { code: 'members.read', label: 'Read members' },
    { code: 'members.manage', label: 'Manage members' },
    { code: 'share-products.read', label: 'Read share products' },
    { code: 'share-products.manage', label: 'Manage share products' },
    { code: 'deposit-products.read', label: 'Read deposit products' },
    { code: 'deposit-products.manage', label: 'Manage deposit products' },
    { code: 'deposit-accounts.read', label: 'Read deposit accounts and the opening queue (also requires customer read)' },
    { code: 'deposit-accounts.open', label: 'Request deposit-account openings (also requires account read, customer read, and product access)' },
    { code: 'deposit-accounts.approve', label: 'Approve or reject openings (also requires account and customer read; maker-checker)' },
    { code: 'loan-products.read', label: 'Read loan products' },
    { code: 'loan-products.manage', label: 'Manage loan products' },
    { code: 'loan-applications.read', label: 'Read loan applications' },
    { code: 'loan-applications.create', label: 'Create loan application drafts' },
    { code: 'loan-applications.submit', label: 'Submit loan applications for eligibility review' },
    { code: 'loan-applications.assess', label: 'Assess loan application eligibility' },
    { code: 'loan-applications.approve', label: 'Approve or decline eligible loan applications' },
    { code: 'loan-applications.security-capture', label: 'Record guarantors and collateral for eligible loan applications' },
    { code: 'loan-applications.sanction', label: 'Record sanction amounts for approved loan applications' },
    { code: 'loan-applications.record-disbursement', label: 'Record a manual disbursement entry after sanction' },
    { code: 'loan-applications.record-repayment-schedule', label: 'Record a principal-only schedule after disbursement' },
    { code: 'loan-applications.record-repayment', label: 'Record manual repayment entries against scheduled principal' },
    { code: 'loan-applications.confirm-repayment', label: 'Confirm staff-reported repayment receipts' },
    { code: 'loan-applications.record-restructuring-request', label: 'Record restructuring requests for scheduled loans' },
    { code: 'loan-applications.assess-restructuring-request', label: 'Assess restructuring requests with notes' },
    { code: 'accounting.chart-of-accounts.read', label: 'Read the organization chart of accounts' },
    { code: 'accounting.chart-of-accounts.manage', label: 'Manage chart-of-accounts setup' },
  ];

  constructor() {
    if (this.isAdministrator()) this.loadOrganizations();
  }

  protected changeOrganization(organizationId: string): void {
    this.selectedOrganizationId = organizationId;
    this.selectedRoleId = '';
    this.roles.set([]);
    this.successMessage.set(null);
    this.pageError.set(null);
    if (organizationId) this.loadRoles(organizationId);
  }

  protected createRole(form: NgForm): void {
    if (form.invalid || !this.selectedOrganizationId || this.rolePermissions().length === 0 || this.creatingRole()) {
      form.control.markAllAsTouched();
      return;
    }
    const payload: CreateOrganizationRolePayload = {
      code: this.roleDraft.code.trim().toUpperCase(),
      name: this.roleDraft.name.trim(),
      permissions: this.rolePermissions(),
    };
    this.creatingRole.set(true);
    this.pageError.set(null);
    this.api.createRole(this.selectedOrganizationId, payload).pipe(finalize(() => this.creatingRole.set(false))).subscribe({
      next: (role) => {
        this.roles.update((items) => [...items, role].sort((a, b) => a.name.localeCompare(b.name)));
        this.selectedRoleId = role.id;
        this.roleDraft = { code: '', name: '' };
        this.rolePermissions.set([]);
        form.resetForm(this.roleDraft);
        void this.router.navigateByUrl('/admin/staff-access/index');
      },
      error: (error: unknown) => this.pageError.set(this.describeError(error)),
    });
  }

  protected createInvitation(form: NgForm): void {
    if (form.invalid || !this.selectedOrganizationId || !this.selectedRoleId || this.submittingInvitation()) {
      form.control.markAllAsTouched();
      return;
    }
    const payload: CreateOrganizationInvitationPayload = {
      email: this.email.trim(),
      displayName: this.displayName.trim(),
      roleId: this.selectedRoleId,
    };
    this.submittingInvitation.set(true);
    this.pageError.set(null);
    this.successMessage.set(null);
    this.api.createInvitation(this.selectedOrganizationId, payload).pipe(finalize(() => this.submittingInvitation.set(false))).subscribe({
      next: (invitation) => {
        this.email = '';
        this.displayName = '';
        form.resetForm({ email: '', displayName: '', roleId: this.selectedRoleId });
        this.successMessage.set(`Invitation sent to ${invitation.email}.`);
      },
      error: (error: unknown) => this.pageError.set(this.describeError(error)),
    });
  }

  private loadOrganizations(): void {
    this.loadingOrganizations.set(true);
    this.api.listOrganizations().pipe(finalize(() => this.loadingOrganizations.set(false))).subscribe({
      next: (organizations) => {
        this.organizations.set(organizations);
        if (organizations[0]) this.changeOrganization(organizations[0].id);
      },
      error: (error: unknown) => this.pageError.set(this.describeError(error)),
    });
  }

  private loadRoles(organizationId: string): void {
    this.loadingRoles.set(true);
    this.api.listRoles(organizationId).pipe(finalize(() => this.loadingRoles.set(false))).subscribe({
      next: (roles) => {
        this.roles.set(roles);
        this.selectedRoleId = roles[0]?.id ?? '';
      },
      error: (error: unknown) => this.pageError.set(this.describeError(error)),
    });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 503) return 'Email delivery is not configured or is unavailable.';
      if (error.status === 409) return 'An account or pending invitation already exists for that email.';
      if (error.status === 403) return 'Platform administrator permission is required.';
      return typeof error.error === 'string' ? error.error : 'The staff access request could not be completed.';
    }
    return 'The staff access request could not be completed.';
  }
}
