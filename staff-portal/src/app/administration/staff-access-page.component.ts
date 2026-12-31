import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { AppIconComponent } from '../shared/app-icon.component';
import { CheckboxFieldComponent } from '../shared/forms/checkbox-field.component';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { PaginationComponent } from '../shared/pagination.component';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import {
  CreateOrganizationInvitationPayload,
  AddExistingOrganizationStaffPayload,
  CreateOrganizationRolePayload,
  InvitationsApiService,
  OrganizationStaffSeatCapacity,
  OrganizationStaffAssignment,
  OrganizationStaffBranch,
  OrganizationRoleSummary,
  OrganizationSummary,
  UpdateOrganizationRolePayload,
} from '../invitations/invitations-api.service';

@Component({
  selector: 'app-staff-access-page',
  imports: [FormsModule, RouterLink, AppIconComponent, CheckboxFieldComponent, PaginationComponent, SelectFieldComponent, TextFieldComponent],
  templateUrl: './staff-access-page.component.html',
})
export class StaffAccessPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(InvitationsApiService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  private assignmentRequestGeneration = 0;
  protected readonly isAdministrator = signal(this.auth.currentUser()?.isPlatformAdministrator ?? false);
  protected readonly activeSection = signal<'invitations' | 'roles' | 'assignments'>('invitations');
  protected readonly pageTitle = computed(() => {
    if (this.isAdministrator()) return 'Add organization owner';
    switch (this.activeSection()) {
      case 'invitations': return 'Add staff members';
      case 'roles': return 'Roles & permissions';
      case 'assignments': return 'Staff assignments';
    }
  });
  protected readonly pageDescription = computed(() => {
    if (this.isAdministrator()) return 'Add an existing account as owner or invite a new organization owner.';
    switch (this.activeSection()) {
      case 'invitations': return 'Add an existing staff account or invite a new staff member with the right organization role.';
      case 'roles': return 'Create roles and control the permissions available to your staff.';
      case 'assignments': return 'Manage each staff member’s shared branch and organization access status.';
    }
  });
  protected readonly canManageOrganizationAccess = computed(() =>
    this.auth.hasActiveOrganizationPermission('organization.staff.manage'),
  );
  protected readonly canAccessStaffPage = computed(() =>
    this.isAdministrator() || this.canManageOrganizationAccess(),
  );
  protected readonly canAccessCurrentSection = computed(() =>
    this.activeSection() === 'invitations'
      ? this.canAccessStaffPage()
      : this.canManageRoles(),
  );
  protected readonly canManageRoles = computed(() =>
    !this.isAdministrator() && this.canManageOrganizationAccess(),
  );
  protected readonly capacity = signal<OrganizationStaffSeatCapacity | null>(null);
  protected readonly ownerPermissions = signal<string[]>([]);
  protected readonly organizations = signal<OrganizationSummary[]>([]);
  protected readonly roles = signal<OrganizationRoleSummary[]>([]);
  protected readonly assignments = signal<OrganizationStaffAssignment[]>([]);
  protected readonly assignmentPage = signal(1);
  protected readonly assignmentPageSize = DEFAULT_PAGE_SIZE;
  protected readonly assignmentTotalCount = signal(0);
  protected readonly appliedAssignmentSearch = signal('');
  protected assignmentSearch = '';
  protected readonly assignmentRoleDrafts = signal<Record<string, string[]>>({});
  protected readonly editingAssignmentRoleId = signal<string | null>(null);
  protected readonly assignmentBranchDrafts = signal<Record<string, string>>({});
  protected readonly assignmentAccessDrafts = signal<Record<string, boolean>>({});
  protected readonly staffBranches = signal<OrganizationStaffBranch[]>([]);
  protected readonly staffBranchOptions = computed(() => [
    { value: '', label: 'No branch assigned' },
    ...this.staffBranches().map((branch) => ({
      value: branch.id,
      label: `${branch.name} (${branch.code})`,
    })),
  ]);
  protected readonly organizationOptions = computed(() =>
    this.organizations().map((organization) => ({
      value: organization.id,
      label: `${organization.name} (${organization.code})`,
    })),
  );
  protected readonly roleOptions = computed(() =>
    this.roles().filter((role) => role.code !== 'OWNER').map((role) => ({
      value: role.id,
      label: `${role.name} (${role.code})`,
    })),
  );
  protected readonly loadingOrganizations = signal(true);
  protected readonly loadingRoles = signal(false);
  protected readonly loadingAssignments = signal(false);
  protected readonly loadingStaffBranches = signal(false);
  protected readonly loadingCapacity = signal(false);
  protected readonly loadingOwnerPermissions = signal(false);
  protected readonly savingOwnerPermissions = signal(false);
  protected readonly submittingInvitation = signal(false);
  protected readonly addingExistingStaff = signal(false);
  protected readonly addingExistingOwner = signal(false);
  protected readonly creatingRole = signal(false);
  protected readonly updatingRole = signal(false);
  protected readonly updatingAssignmentId = signal<string | null>(null);
  protected readonly pageError = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);
  protected readonly fieldErrors = signal<Record<string, string>>({});
  protected selectedOrganizationId = '';
  protected selectedRoleId = '';
  protected selectedExistingRoleIds: string[] = [];
  protected editingRoleId = '';
  protected email = '';
  protected existingStaffEmail = '';
  protected existingStaffBranchId = '';
  protected invitationBranchId = '';
  protected existingOwnerEmail = '';
  protected displayName = '';
  protected roleDraft = { code: '', name: '' };
  protected editingRoleName = '';
  protected readonly rolePermissions = signal<string[]>([]);
  protected readonly editingRolePermissions = signal<string[]>([]);
  protected readonly permissionGroups = computed(() => {
    const categories = [
      { id: 'organization', label: 'Organization & staff', icon: 'users' as const, prefixes: ['organization.'] },
      { id: 'branches', label: 'Branches & cash', icon: 'moneyTransfer' as const, prefixes: ['branches.'] },
      { id: 'customers', label: 'Customers & membership', icon: 'addressCard' as const, prefixes: ['customers.', 'membership.'] },
      { id: 'members', label: 'Members', icon: 'userCheck' as const, prefixes: ['members.'] },
      { id: 'shares', label: 'Shares & deposits', icon: 'piggyBank' as const, prefixes: ['share-products.', 'share-accounts.'] },
      { id: 'deposits', label: 'Deposit products & accounts', icon: 'wallet' as const, prefixes: ['deposit-'] },
      { id: 'loans', label: 'Lending', icon: 'moneyWave' as const, prefixes: ['loan-'] },
      { id: 'accounting', label: 'Accounting', icon: 'bookOpen' as const, prefixes: ['accounting.'] },
      { id: 'payments', label: 'Payments', icon: 'moneyTransfer' as const, prefixes: ['payments.'] },
      { id: 'inventory', label: 'Inventory', icon: 'boxes' as const, prefixes: ['inventory.'] },
      { id: 'hr', label: 'Human resources', icon: 'peopleGroup' as const, prefixes: ['hr.'] },
      { id: 'reports', label: 'Reports', icon: 'chartColumn' as const, prefixes: ['reports.'] },
      { id: 'notifications', label: 'Notifications', icon: 'bell' as const, prefixes: ['notifications.'] },
      { id: 'audit', label: 'Audit & compliance', icon: 'clock' as const, prefixes: ['audit.'] },
    ];

    return categories.map((category) => ({
      ...category,
      permissions: this.permissionOptions.filter((permission) =>
        category.prefixes.some((prefix) => permission.code.startsWith(prefix)),
      ),
    })).filter((category) => category.permissions.length > 0);
  });
  protected readonly permissionOptions = [
    { code: 'organization.staff.manage', label: 'Manage organization staff, roles, and invitations' },
    { code: 'branches.read', label: 'Read branches' },
    { code: 'branches.manage', label: 'Manage branches' },
    { code: 'branches.business-days.read', label: 'Read branch business-day history (also requires branch read)' },
    { code: 'branches.business-days.open', label: 'Open branch business days (also requires branch read)' },
    { code: 'branches.business-days.close', label: 'Close branch business days (also requires branch read)' },
    { code: 'branches.teller-sessions.read', label: 'Read teller-session history (also requires branch read)' },
    { code: 'branches.teller-sessions.open', label: 'Open teller sessions (also requires branch read)' },
    { code: 'branches.teller-sessions.close', label: 'Close your own teller sessions (also requires branch read)' },
    { code: 'branches.teller-sessions.transfer', label: 'Transfer cash between open teller sessions (also requires branch read)' },
    { code: 'branches.teller-cash-transactions.record', label: 'Record teller cash deposits and withdrawals (requires teller sessions, deposit-account, customer, and product read)' },
    { code: 'branches.teller-cash-transactions.approve', label: 'Approve and post teller cash transactions (requires ledger and accounting-period access)' },
    { code: 'customers.read', label: 'Read customers' },
    { code: 'customers.create', label: 'Create customers' },
    { code: 'customers.verify', label: 'Review KYC' },
    { code: 'membership.read', label: 'Read membership applications' },
    { code: 'membership.apply', label: 'Create and submit applications' },
    { code: 'membership.review', label: 'Review membership eligibility' },
    { code: 'membership.final-approve', label: 'Make final membership decisions and activate members (also requires members.manage)' },
    { code: 'members.read', label: 'Read members' },
    { code: 'members.manage', label: 'Manage members' },
    { code: 'share-products.read', label: 'Read share products' },
    { code: 'share-products.manage', label: 'Manage share products' },
    { code: 'share-accounts.read', label: 'Read member share accounts' },
    { code: 'share-accounts.open', label: 'Open share accounts for active members (requires member, customer, and share-product access)' },
    { code: 'share-accounts.purchase', label: 'Record cash share purchases (requires teller-session and share-account access)' },
    { code: 'share-accounts.approve', label: 'Approve or reject share purchases (maker-checker)' },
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
    { code: 'loan-applications.record-disbursement', label: 'Legacy combined request and approval access for loan disbursements' },
    { code: 'loan-applications.disbursement-request', label: 'Request loan disbursements (Maker)' },
    { code: 'loan-applications.approve-disbursement', label: 'Approve or reject loan disbursements (Checker)' },
    { code: 'loan-applications.record-repayment-schedule', label: 'Record or use repayment schedules after disbursement' },
    { code: 'loan-applications.record-repayment', label: 'Record repayments through teller cash or bank transfer' },
    { code: 'loan-applications.confirm-repayment', label: 'Confirm repayment receipts and post them to the ledger' },
    { code: 'loan-applications.accrue-interest', label: 'Accrue scheduled due-date interest' },
    { code: 'loan-applications.assess-late-fee', label: 'Assess policy late fees after the grace period' },
    { code: 'loan-applications.record-restructuring-request', label: 'Record restructuring requests for scheduled loans' },
    { code: 'loan-applications.assess-restructuring-request', label: 'Assess restructuring requests with notes' },
    { code: 'loan-applications.approve-restructuring', label: 'Approve restructuring and replace the repayment schedule' },
    { code: 'loan-applications.manage-lifecycle', label: 'Legacy combined request and approval access for lifecycle actions' },
    { code: 'loan-applications.lifecycle-request', label: 'Request loan recovery, payoff, closure, and write-off actions (Maker)' },
    { code: 'loan-applications.approve-lifecycle-action', label: 'Approve or reject loan lifecycle actions (Checker)' },
    { code: 'loan-applications.reverse-repayment', label: 'Legacy combined request and approval access for repayment reversals' },
    { code: 'loan-applications.repayment-reversal-request', label: 'Request confirmed repayment reversals (Maker)' },
    { code: 'loan-applications.approve-repayment-reversal', label: 'Approve repayment reversals (Checker)' },
    { code: 'loan-applications.reverse-charge', label: 'Legacy combined request and approval access for charge reversals' },
    { code: 'loan-applications.charge-reversal-request', label: 'Request late-fee charge reversals (Maker)' },
    { code: 'loan-applications.approve-charge-reversal', label: 'Approve charge reversals (Checker)' },
    { code: 'accounting.chart-of-accounts.read', label: 'Read the organization chart of accounts' },
    { code: 'accounting.chart-of-accounts.manage', label: 'Manage chart-of-accounts setup' },
    { code: 'accounting.journal-vouchers.read', label: 'Read journal vouchers' },
    { code: 'accounting.journal-vouchers.manage', label: 'Create, edit, and discard draft journal vouchers (also requires chart-of-accounts read or manage)' },
    { code: 'accounting.journal-vouchers.post', label: 'Post balanced vouchers to the ledger (maker-checker)' },
    { code: 'accounting.periods.read', label: 'Read accounting periods' },
    { code: 'accounting.periods.manage', label: 'Create organization accounting periods' },
    { code: 'accounting.periods.close', label: 'Close accounting periods (maker-checker)' },
    { code: 'payments.read', label: 'Read payment transactions' },
    { code: 'payments.record', label: 'Record payment transactions' },
    { code: 'payments.confirm', label: 'Confirm or reject payment transactions' },
    { code: 'payments.reconcile', label: 'Reconcile payment transactions' },
    { code: 'inventory.read', label: 'Read suppliers, stock locations, and inventory items' },
    { code: 'inventory.manage', label: 'Manage suppliers, stock locations, and inventory items' },
    { code: 'inventory.purchase-orders.record', label: 'Record purchase orders (Maker)' },
    { code: 'inventory.purchase-orders.approve', label: 'Approve or reject purchase orders (Checker)' },
    { code: 'inventory.stock-movements.record', label: 'Record stock movements (Maker)' },
    { code: 'inventory.stock-movements.approve', label: 'Approve or reject stock movements (Checker)' },
    { code: 'hr.read', label: 'Read employees, attendance, and payroll runs' },
    { code: 'hr.manage', label: 'Manage employees and attendance' },
    { code: 'hr.leave.request', label: 'Submit own employee leave requests' },
    { code: 'hr.leave.read', label: 'Read employee leave requests and balances' },
    { code: 'hr.leave.manage', label: 'Manage leave types, calendars, and submissions' },
    { code: 'hr.leave.approve', label: 'Approve or reject employee leave requests' },
    { code: 'hr.payroll.manage', label: 'Create and submit payroll runs' },
    { code: 'hr.payroll.approve', label: 'Approve payroll runs' },
    { code: 'reports.read', label: 'Read organization reports and dashboard' },
    { code: 'reports.export', label: 'Export organization reports' },
    { code: 'notifications.read', label: 'Read notification delivery history' },
    { code: 'notifications.manage', label: 'Create and send organization notifications' },
    { code: 'audit.read', label: 'Read the organization audit log' },
  ];

  constructor() {
    const section = this.route.snapshot.data['section'];
    if (section === 'roles' || section === 'assignments') {
      this.activeSection.set(section);
    }
    if (this.isAdministrator()) {
      if (this.activeSection() === 'invitations') this.loadOrganizations();
    } else if (this.canManageOrganizationAccess()) {
      const organizationId = this.auth.activeOrganizationId();
      if (organizationId) this.changeOrganization(organizationId);
    }
  }

  protected changeOrganization(organizationId: string): void {
    if (!this.isAdministrator() && organizationId !== this.auth.activeOrganizationId()) return;
    this.selectedOrganizationId = organizationId;
    this.selectedRoleId = '';
    this.editingRoleId = '';
    this.editingRoleName = '';
    this.roles.set([]);
    this.assignments.set([]);
    this.assignmentRequestGeneration++;
    this.loadingAssignments.set(false);
    this.assignmentPage.set(1);
    this.assignmentTotalCount.set(0);
    this.assignmentSearch = '';
    this.appliedAssignmentSearch.set('');
    this.assignmentRoleDrafts.set({});
    this.editingAssignmentRoleId.set(null);
    this.assignmentBranchDrafts.set({});
    this.assignmentAccessDrafts.set({});
    this.staffBranches.set([]);
    this.existingStaffBranchId = '';
    this.invitationBranchId = '';
    this.capacity.set(null);
    this.ownerPermissions.set([]);
    this.editingRolePermissions.set([]);
    this.successMessage.set(null);
    this.pageError.set(null);
    this.fieldErrors.set({});
    if (organizationId) {
      if (this.activeSection() === 'invitations') this.loadCapacity(organizationId);
      if (this.isAdministrator() && this.activeSection() === 'invitations') {
        this.loadOwnerPermissions(organizationId);
      }
      if (!this.isAdministrator()) {
        this.loadRoles(organizationId);
        this.loadStaffBranches(organizationId);
        if (this.activeSection() === 'assignments') {
          this.loadAssignments(organizationId);
        }
      }
    }
  }

  protected selectRoleToEdit(roleId: string): void {
    this.editingRoleId = roleId;
    const role = this.roles().find((item) => item.id === roleId);
    const editableRole = role?.code === 'OWNER' ? undefined : role;
    this.editingRoleName = editableRole?.name ?? '';
    const availablePermissions = new Set(this.permissionOptions.map((permission) => permission.code));
    const selectedPermissions = (editableRole?.permissions ?? [])
      .map((item) => item.permissionCode)
      .filter((permission) => availablePermissions.has(permission));
    this.editingRolePermissions.set([...new Set(selectedPermissions)]);
  }

  protected selectedEditingRole(): OrganizationRoleSummary | null {
    return this.roles().find((role) => role.id === this.editingRoleId) ?? null;
  }

  protected setEditingRolePermission(permission: string, checked: boolean): void {
    this.editingRolePermissions.update((items) =>
      checked ? [...new Set([...items, permission])] : items.filter((item) => item !== permission),
    );
  }

  protected clearFieldError(fieldKey: string): void {
    this.fieldErrors.update((errors) => {
      if (!(fieldKey in errors)) return errors;
      const { [fieldKey]: _removed, ...remaining } = errors;
      return remaining;
    });
  }

  protected setOwnerPermission(permission: string, checked: boolean): void {
    this.ownerPermissions.update((items) =>
      checked ? [...new Set([...items, permission])] : items.filter((item) => item !== permission),
    );
  }

  protected seatUsagePercentage(): number {
    const seats = this.capacity();
    return seats?.staffSeatLimit
      ? Math.min(100, Math.round((seats.occupiedSeats / seats.staffSeatLimit) * 100))
      : 0;
  }

  protected saveOwnerPermissions(): void {
    if (
      !this.isAdministrator() ||
      !this.selectedOrganizationId ||
      this.ownerPermissions().length === 0 ||
      this.savingOwnerPermissions()
    ) {
      return;
    }

    const organizationId = this.selectedOrganizationId;
    this.savingOwnerPermissions.set(true);
    this.pageError.set(null);
    this.successMessage.set(null);
    this.api.updateOwnerPermissions(organizationId, this.ownerPermissions())
      .pipe(finalize(() => this.savingOwnerPermissions.set(false)))
      .subscribe({
        next: (permissions) => {
          if (this.selectedOrganizationId !== organizationId) return;
          this.ownerPermissions.set(permissions);
          this.successMessage.set('Organization owner permissions saved.');
        },
        error: (error: unknown) => this.pageError.set(this.describeError(error)),
      });
  }

  protected updateRole(form: NgForm): void {
    if (
      form.invalid ||
      !this.canManageRoles() ||
      !this.selectedOrganizationId ||
      !this.editingRoleId ||
      this.editingRolePermissions().length === 0 ||
      this.updatingRole()
    ) {
      form.control.markAllAsTouched();
      return;
    }

    const payload: UpdateOrganizationRolePayload = {
      name: this.editingRoleName.trim(),
      permissions: this.editingRolePermissions(),
    };
    this.updatingRole.set(true);
    this.pageError.set(null);
    this.successMessage.set(null);
    this.api.updateRole(this.selectedOrganizationId, this.editingRoleId, payload)
      .pipe(finalize(() => this.updatingRole.set(false)))
      .subscribe({
        next: (role) => {
          this.roles.update((items) => items.map((item) => item.id === role.id ? role : item));
          this.editingRoleName = role.name;
          this.editingRolePermissions.set(role.permissions.map((item) => item.permissionCode));
          this.successMessage.set(`Role "${role.name}" updated.`);
        },
        error: (error: unknown) => this.pageError.set(this.describeError(error)),
      });
  }

  protected saveAssignmentSection(
    assignment: OrganizationStaffAssignment,
    section: 'roles' | 'branch' | 'access',
  ): void {
    if (!this.canManageRoles() || !this.selectedOrganizationId || this.updatingAssignmentId()) return;

    const roleIds = section === 'roles' ? this.assignmentRoleIds(assignment) : assignment.roleIds;
    if (roleIds.length === 0) return;
    if (section === 'roles' && assignment.roleCode === 'OWNER') return;

    const isActive = section === 'access'
      ? this.assignmentAccessValue(assignment)
      : assignment.isActive;
    if (
      section === 'access' &&
      assignment.roleCode === 'OWNER'
    ) return;
    if (isActive && !assignment.isActive && !this.canActivateAssignment(assignment)) return;

    this.updatingAssignmentId.set(assignment.userId);
    this.pageError.set(null);
    this.successMessage.set(null);
    this.api.updateAssignment(this.selectedOrganizationId, assignment.userId, {
      roleIds,
      isActive,
      branchId: section === 'branch'
        ? this.assignmentBranchValue(assignment) || null
        : assignment.branchId,
    }).pipe(finalize(() => this.updatingAssignmentId.set(null))).subscribe({
      next: (updated) => {
        this.assignments.update((items) =>
          items.map((item) => item.userId === updated.userId ? updated : item),
        );
        this.clearAssignmentDraft(updated.userId, section);
        if (section === 'roles') this.editingAssignmentRoleId.set(null);
        const label = section === 'roles'
          ? 'Roles'
          : section === 'branch' ? 'Branch assignment' : 'Organization access';
        this.successMessage.set(`${label} updated for ${updated.displayName}.`);
      },
      error: (error: unknown) => this.pageError.set(this.describeError(error)),
    });
  }

  protected assignmentRoleIds(assignment: OrganizationStaffAssignment): string[] {
    return this.assignmentRoleDrafts()[assignment.userId] ?? assignment.roleIds;
  }

  protected assignmentBranchValue(assignment: OrganizationStaffAssignment): string {
    return this.assignmentBranchDrafts()[assignment.userId] ?? assignment.branchId ?? '';
  }

  protected assignmentAccessValue(assignment: OrganizationStaffAssignment): boolean {
    return this.assignmentAccessDrafts()[assignment.userId] ?? assignment.isActive;
  }

  protected assignmentRolesChanged(assignment: OrganizationStaffAssignment): boolean {
    const selected = this.assignmentRoleIds(assignment);
    return selected.length !== assignment.roleIds.length ||
      selected.some((roleId) => !assignment.roleIds.includes(roleId));
  }

  protected assignmentBranchChanged(assignment: OrganizationStaffAssignment): boolean {
    return this.assignmentBranchValue(assignment) !== (assignment.branchId ?? '');
  }

  protected assignmentAccessChanged(assignment: OrganizationStaffAssignment): boolean {
    return this.assignmentAccessValue(assignment) !== assignment.isActive;
  }

  protected canActivateAssignment(assignment: OrganizationStaffAssignment): boolean {
    return assignment.userIsActive && assignment.emailConfirmed;
  }

  protected toggleAssignmentRole(
    assignment: OrganizationStaffAssignment,
    roleId: string,
    checked: boolean,
  ): void {
    const current = this.assignmentRoleIds(assignment);
    const roleIds = checked
      ? [...new Set([...current, roleId])]
      : current.filter((selectedRoleId) => selectedRoleId !== roleId);
    this.assignmentRoleDrafts.update((drafts) => ({ ...drafts, [assignment.userId]: roleIds }));
  }

  protected toggleAssignmentRoleEditor(assignment: OrganizationStaffAssignment): void {
    if (this.editingAssignmentRoleId() === assignment.userId) {
      this.editingAssignmentRoleId.set(null);
      return;
    }
    this.pageError.set(null);
    this.successMessage.set(null);
    this.editingAssignmentRoleId.set(assignment.userId);
  }

  protected setAssignmentBranch(assignment: OrganizationStaffAssignment, branchId: string): void {
    this.assignmentBranchDrafts.update((drafts) => ({ ...drafts, [assignment.userId]: branchId }));
  }

  protected setAssignmentAccess(assignment: OrganizationStaffAssignment, isActive: boolean): void {
    this.assignmentAccessDrafts.update((drafts) => ({ ...drafts, [assignment.userId]: isActive }));
  }

  protected toggleAssignmentAccess(assignment: OrganizationStaffAssignment, isActive: boolean): void {
    this.setAssignmentAccess(assignment, isActive);
  }

  protected searchAssignments(): void {
    if (!this.selectedOrganizationId) return;
    const search = this.assignmentSearch.trim();
    this.assignmentSearch = search;
    this.appliedAssignmentSearch.set(search);
    this.editingAssignmentRoleId.set(null);
    this.assignmentPage.set(1);
    this.loadAssignments(this.selectedOrganizationId, 1, search);
  }

  protected clearAssignmentSearch(): void {
    this.assignmentSearch = '';
    this.searchAssignments();
  }

  protected changeAssignmentPage(page: number): void {
    if (!this.selectedOrganizationId || page === this.assignmentPage()) return;
    this.editingAssignmentRoleId.set(null);
    this.assignmentPage.set(page);
    this.loadAssignments(this.selectedOrganizationId, page, this.appliedAssignmentSearch());
  }

  private clearAssignmentDraft(
    userId: string,
    section: 'roles' | 'branch' | 'access',
  ): void {
    if (section === 'roles') {
      this.assignmentRoleDrafts.update((drafts) => {
        const next = { ...drafts };
        delete next[userId];
        return next;
      });
    } else if (section === 'branch') {
      this.assignmentBranchDrafts.update((drafts) => {
        const next = { ...drafts };
        delete next[userId];
        return next;
      });
    } else {
      this.assignmentAccessDrafts.update((drafts) => {
        const next = { ...drafts };
        delete next[userId];
        return next;
      });
    }
  }

  protected toggleExistingRole(roleId: string, checked: boolean): void {
    this.clearFieldError('existingStaffRoles');
    this.selectedExistingRoleIds = checked
      ? [...this.selectedExistingRoleIds, roleId]
      : this.selectedExistingRoleIds.filter((selectedRoleId) => selectedRoleId !== roleId);
  }

  protected createRole(form: NgForm): void {
    if (!this.canManageRoles() || form.invalid || !this.selectedOrganizationId || this.rolePermissions().length === 0 || this.creatingRole()) {
      form.control.markAllAsTouched();
      return;
    }
    if (this.roleDraft.code.trim().toUpperCase() === 'OWNER') {
      this.pageError.set('The OWNER role is reserved for the organization owner.');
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
        void this.router.navigateByUrl('/admin/staff-access/roles');
      },
      error: (error: unknown) => this.pageError.set(this.describeError(error)),
    });
  }

  protected createOwnerInvitation(form: NgForm): void {
    if (
      !this.isAdministrator() ||
      form.invalid ||
      !this.selectedOrganizationId ||
      !this.capacity()?.availableSeats ||
      this.submittingInvitation()
    ) {
      form.control.markAllAsTouched();
      return;
    }

    this.submittingInvitation.set(true);
    this.pageError.set(null);
    this.successMessage.set(null);
    this.fieldErrors.set({});
    this.api.createOwnerInvitation(this.selectedOrganizationId, {
      email: this.email.trim(),
      displayName: this.displayName.trim(),
    }).pipe(finalize(() => this.submittingInvitation.set(false))).subscribe({
      next: (invitation) => {
        this.email = '';
        this.displayName = '';
        form.resetForm({ email: '', displayName: '' });
        this.successMessage.set(`Owner invitation sent to ${invitation.email}.`);
        this.loadCapacity(this.selectedOrganizationId);
      },
      error: (error: unknown) => this.showFormError(error, {
        email: 'ownerEmail',
        displayname: 'ownerName',
      }),
    });
  }

  protected addExistingOwner(form: NgForm): void {
    if (
      !this.isAdministrator() ||
      form.invalid ||
      !this.selectedOrganizationId ||
      !this.capacity()?.availableSeats ||
      this.addingExistingOwner()
    ) {
      form.control.markAllAsTouched();
      return;
    }

    const organizationId = this.selectedOrganizationId;
    this.addingExistingOwner.set(true);
    this.pageError.set(null);
    this.successMessage.set(null);
    this.fieldErrors.set({});
    this.api.addExistingOwner(organizationId, this.existingOwnerEmail.trim())
      .pipe(finalize(() => this.addingExistingOwner.set(false)))
      .subscribe({
        next: (assignment) => {
          this.existingOwnerEmail = '';
          form.resetForm({ existingOwnerEmail: '' });
          this.successMessage.set(`${assignment.displayName} was added as the organization owner.`);
          this.loadCapacity(organizationId);
        },
        error: (error: unknown) => this.showFormError(error, { email: 'existingOwnerEmail' }),
      });
  }

  protected createInvitation(form: NgForm): void {
    if (
      !this.canManageRoles() ||
      form.invalid ||
      !this.selectedOrganizationId ||
      !this.selectedRoleId ||
      !this.capacity()?.availableSeats ||
      this.submittingInvitation()
    ) {
      form.control.markAllAsTouched();
      return;
    }

    const payload: CreateOrganizationInvitationPayload = {
      email: this.email.trim(),
      displayName: this.displayName.trim(),
      roleId: this.selectedRoleId,
      branchId: this.invitationBranchId || null,
    };
    this.submittingInvitation.set(true);
    this.pageError.set(null);
    this.successMessage.set(null);
    this.fieldErrors.set({});
    this.api.createInvitation(this.selectedOrganizationId, payload).pipe(finalize(() => this.submittingInvitation.set(false))).subscribe({
      next: (invitation) => {
        this.email = '';
        this.displayName = '';
        this.invitationBranchId = '';
        form.resetForm({ email: '', displayName: '', roleId: this.selectedRoleId, branchId: '' });
        this.successMessage.set(`Invitation sent to ${invitation.email}.`);
        this.loadCapacity(this.selectedOrganizationId);
      },
      error: (error: unknown) => this.showFormError(error, {
        email: 'inviteEmail',
        displayname: 'inviteName',
        roleid: 'inviteRole',
        branchid: 'inviteBranch',
      }),
    });
  }

  protected addExistingStaff(form: NgForm): void {
    if (
      !this.canManageRoles() ||
      form.invalid ||
      !this.selectedOrganizationId ||
      this.selectedExistingRoleIds.length === 0 ||
      !this.capacity()?.availableSeats ||
      this.addingExistingStaff()
    ) {
      form.control.markAllAsTouched();
      return;
    }

    const payload: AddExistingOrganizationStaffPayload = {
      email: this.existingStaffEmail.trim(),
      roleIds: this.selectedExistingRoleIds,
      branchId: this.existingStaffBranchId || null,
    };
    const organizationId = this.selectedOrganizationId;
    this.addingExistingStaff.set(true);
    this.pageError.set(null);
    this.successMessage.set(null);
    this.fieldErrors.set({});
    this.api.addExistingStaff(organizationId, payload)
      .pipe(finalize(() => this.addingExistingStaff.set(false)))
      .subscribe({
        next: (assignment) => {
          this.existingStaffEmail = '';
          this.existingStaffBranchId = '';
          this.selectedExistingRoleIds = [];
          form.resetForm({ existingStaffEmail: '', branchId: '' });
          if (this.activeSection() === 'assignments') {
            this.assignmentPage.set(1);
            this.assignmentSearch = '';
            this.appliedAssignmentSearch.set('');
            this.loadAssignments(organizationId, 1, '');
          }
          this.successMessage.set(`${assignment.displayName} was added to this organization.`);
          this.loadCapacity(organizationId);
        },
        error: (error: unknown) => this.showFormError(error, {
          email: 'existingStaffEmail',
          roleids: 'existingStaffRoles',
          roleid: 'existingStaffRoles',
          branchid: 'existingStaffBranch',
        }),
      });
  }

  private loadOrganizations(): void {
    this.loadingOrganizations.set(true);
    this.api.listOrganizations().pipe(finalize(() => this.loadingOrganizations.set(false))).subscribe({
      next: (organizations) => {
        this.organizations.set(organizations);
        const requestedId = this.route.snapshot.queryParamMap.get('organizationId');
        const selected = organizations.find((organization) => organization.id === requestedId) ?? organizations[0];
        if (selected) this.changeOrganization(selected.id);
      },
      error: (error: unknown) => this.pageError.set(this.describeError(error)),
    });
  }

  private loadCapacity(organizationId: string): void {
    this.loadingCapacity.set(true);
    this.api.getOrganizationStaffSeatCapacity(organizationId, this.isAdministrator())
      .pipe(finalize(() => this.loadingCapacity.set(false)))
      .subscribe({
        next: (capacity) => this.capacity.set(capacity),
        error: (error: unknown) => this.pageError.set(this.describeError(error)),
      });
  }

  private loadOwnerPermissions(organizationId: string): void {
    this.loadingOwnerPermissions.set(true);
    this.api.getOwnerPermissions(organizationId)
      .pipe(finalize(() => this.loadingOwnerPermissions.set(false)))
      .subscribe({
        next: (permissions) => {
          if (this.selectedOrganizationId === organizationId) this.ownerPermissions.set(permissions);
        },
        error: (error: unknown) => {
          if (this.selectedOrganizationId === organizationId) {
            this.pageError.set(this.describeError(error));
          }
        },
      });
  }

  private loadRoles(organizationId: string): void {
    this.loadingRoles.set(true);
    this.api.listRoles(organizationId).pipe(finalize(() => this.loadingRoles.set(false))).subscribe({
      next: (roles) => {
        this.roles.set(roles);
        const firstEditableRole = roles.find((role) => role.code !== 'OWNER');
        this.selectedRoleId = firstEditableRole?.id ?? '';
        this.selectRoleToEdit(firstEditableRole?.id ?? '');
      },
      error: (error: unknown) => this.pageError.set(this.describeError(error)),
    });
  }

  private loadAssignments(
    organizationId: string,
    page = this.assignmentPage(),
    search = this.appliedAssignmentSearch(),
  ): void {
    const requestGeneration = ++this.assignmentRequestGeneration;
    this.loadingAssignments.set(true);
    this.pageError.set(null);
    this.api.listAssignments(organizationId, page, this.assignmentPageSize, search)
      .pipe(finalize(() => {
        if (requestGeneration === this.assignmentRequestGeneration) {
          this.loadingAssignments.set(false);
        }
      }))
      .subscribe({
        next: (result) => {
          if (requestGeneration !== this.assignmentRequestGeneration ||
              this.selectedOrganizationId !== organizationId) return;
          if (
            !result ||
            !Array.isArray(result.items) ||
            !Number.isInteger(result.page) ||
            !Number.isInteger(result.pageSize) ||
            !Number.isInteger(result.totalCount)
          ) {
            this.assignments.set([]);
            this.assignmentTotalCount.set(0);
            this.pageError.set('The server returned an invalid staff assignment page. Restart the API and try again.');
            return;
          }
          this.assignments.set(result.items);
          this.assignmentPage.set(result.page);
          this.assignmentTotalCount.set(result.totalCount);
        },
        error: (error: unknown) => {
          if (requestGeneration === this.assignmentRequestGeneration &&
              this.selectedOrganizationId === organizationId) {
            this.assignments.set([]);
            this.assignmentTotalCount.set(0);
            this.pageError.set(this.describeError(error));
          }
        },
      });
  }

  private loadStaffBranches(organizationId: string): void {
    this.loadingStaffBranches.set(true);
    this.api.listStaffBranches(organizationId)
      .pipe(finalize(() => this.loadingStaffBranches.set(false)))
      .subscribe({
        next: (branches) => {
          if (this.selectedOrganizationId === organizationId) this.staffBranches.set(branches);
        },
        error: (error: unknown) => {
          if (this.selectedOrganizationId === organizationId) {
            this.pageError.set(this.describeError(error));
          }
        },
      });
  }

  private showFormError(error: unknown, fieldMap: Record<string, string>): void {
    if (error instanceof HttpErrorResponse) {
      const body = error.error as { errors?: Record<string, string[]> } | null;
      const errors = body?.errors;
      if (errors) {
        const mappedErrors: Record<string, string> = {};
        for (const [serverField, messages] of Object.entries(errors)) {
          const field = serverField.split('.').at(-1)?.toLowerCase() ?? '';
          const fieldKey = fieldMap[field];
          const message = messages?.find((item) => item.trim());
          if (fieldKey && message) mappedErrors[fieldKey] = message;
        }
        if (Object.keys(mappedErrors).length > 0) {
          this.fieldErrors.set(mappedErrors);
          this.pageError.set(null);
          return;
        }
      }
    }

    this.pageError.set(this.describeError(error));
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 503) return 'Email delivery is not configured or is unavailable.';
      if (error.status === 409 && typeof error.error === 'string') return error.error;
      if (error.status === 409) return 'An account or pending invitation already exists for that email.';
      if (error.status === 403) return this.isAdministrator()
        ? 'Platform administrator permission is required.'
        : 'Your organization role is not permitted to manage staff access.';
      return typeof error.error === 'string' ? error.error : 'The staff access request could not be completed.';
    }
    return 'The staff access request could not be completed.';
  }
}
