import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export interface OrganizationSummary {
  id: string;
  code: string;
  name: string;
  staffSeatLimit: number;
}

export interface OrganizationStaffSeatCapacity {
  staffSeatLimit: number;
  occupiedSeats: number;
  availableSeats: number;
}

export interface OrganizationRoleSummary {
  id: string;
  code: string;
  name: string;
  permissions: { permissionCode: string }[];
}

export interface CreateOrganizationInvitationPayload {
  email: string;
  displayName: string;
  roleId: string;
  branchId: string | null;
}

export interface OrganizationInvitationResponse {
  id: string;
  email: string;
  expiresAt: string;
}

export interface CreateOrganizationPayload {
  code: string;
  name: string;
  registrationNumber: string | null;
  address: string | null;
  phone: string | null;
  email: string | null;
  currencyCode: string;
  staffSeatLimit: number;
}

export interface CreateOrganizationRolePayload {
  code: string;
  name: string;
  permissions: string[];
}

export interface UpdateOrganizationRolePayload {
  name: string;
  permissions: string[];
}

export interface OrganizationStaffAssignment {
  userId: string;
  displayName: string;
  email: string | null;
  roleId: string;
  roleCode: string;
  roleName: string;
  roleIds: string[];
  roles: { id: string; code: string; name: string }[];
  branchId: string | null;
  isActive: boolean;
  userIsActive: boolean;
  emailConfirmed: boolean;
}

export interface UpdateOrganizationStaffAssignmentPayload {
  roleIds: string[];
  isActive: boolean;
  branchId: string | null;
}

export interface AddExistingOrganizationStaffPayload {
  email: string;
  roleIds: string[];
  branchId: string | null;
}

export interface OrganizationStaffBranch {
  id: string;
  code: string;
  name: string;
}

@Injectable({ providedIn: 'root' })
export class InvitationsApiService {
  private readonly http = inject(HttpClient);

  listOrganizations(): Observable<OrganizationSummary[]> {
    return this.http.get<OrganizationSummary[]>('/api/v1/organizations');
  }

  listOrganizationsPage(page: number, pageSize: number): Observable<PagedResult<OrganizationSummary>> {
    return this.http.get<PagedResult<OrganizationSummary>>('/api/v1/organizations/paged', {
      params: { page, pageSize },
    });
  }

  createOrganization(payload: CreateOrganizationPayload): Observable<OrganizationSummary> {
    return this.http.post<OrganizationSummary>('/api/v1/organizations', payload);
  }

  updateOrganizationStaffSeatLimit(
    organizationId: string,
    staffSeatLimit: number,
  ): Observable<OrganizationStaffSeatCapacity> {
    return this.http.put<OrganizationStaffSeatCapacity>(
      `/api/v1/organizations/${organizationId}/staff-seat-limit`,
      { staffSeatLimit },
    );
  }

  getOwnerPermissions(organizationId: string): Observable<string[]> {
    return this.http.get<string[]>(`/api/v1/organizations/${organizationId}/owner-permissions`);
  }

  updateOwnerPermissions(organizationId: string, permissions: string[]): Observable<string[]> {
    return this.http.put<string[]>(
      `/api/v1/organizations/${organizationId}/owner-permissions`,
      { permissions },
    );
  }

  getOrganizationStaffSeatCapacity(
    organizationId: string,
    isPlatformAdministrator: boolean,
  ): Observable<OrganizationStaffSeatCapacity> {
    const url = isPlatformAdministrator
      ? `/api/v1/organizations/${organizationId}/staff-seat-capacity`
      : `/api/v1/organization-access/${organizationId}/staff-capacity`;
    return this.http.get<OrganizationStaffSeatCapacity>(url);
  }

  listRoles(organizationId: string): Observable<OrganizationRoleSummary[]> {
    return this.http.get<OrganizationRoleSummary[]>(
      `/api/v1/organization-access/${organizationId}/roles`,
    );
  }

  createRole(
    organizationId: string,
    payload: CreateOrganizationRolePayload,
  ): Observable<OrganizationRoleSummary> {
    return this.http.post<OrganizationRoleSummary>(
      `/api/v1/organization-access/${organizationId}/roles`,
      payload,
    );
  }

  updateRole(
    organizationId: string,
    roleId: string,
    payload: UpdateOrganizationRolePayload,
  ): Observable<OrganizationRoleSummary> {
    return this.http.put<OrganizationRoleSummary>(
      `/api/v1/organization-access/${organizationId}/roles/${roleId}`,
      payload,
    );
  }

  listAssignments(
    organizationId: string,
    page: number,
    pageSize: number,
    search: string,
  ): Observable<PagedResult<OrganizationStaffAssignment>> {
    return this.http.get<PagedResult<OrganizationStaffAssignment>>(
      `/api/v1/organization-access/${organizationId}/assignments`,
      { params: { page, pageSize, search } },
    );
  }

  listStaffBranches(organizationId: string): Observable<OrganizationStaffBranch[]> {
    return this.http.get<OrganizationStaffBranch[]>(
      `/api/v1/organization-access/${organizationId}/branches`,
    );
  }

  updateAssignment(
    organizationId: string,
    userId: string,
    payload: UpdateOrganizationStaffAssignmentPayload,
  ): Observable<OrganizationStaffAssignment> {
    return this.http.put<OrganizationStaffAssignment>(
      `/api/v1/organization-access/${organizationId}/assignments/${userId}`,
      payload,
    );
  }

  addExistingStaff(
    organizationId: string,
    payload: AddExistingOrganizationStaffPayload,
  ): Observable<OrganizationStaffAssignment> {
    return this.http.post<OrganizationStaffAssignment>(
      `/api/v1/organization-access/${organizationId}/assignments`,
      payload,
    );
  }

  createInvitation(
    organizationId: string,
    payload: CreateOrganizationInvitationPayload,
  ): Observable<OrganizationInvitationResponse> {
    return this.http.post<OrganizationInvitationResponse>(
      `/api/v1/organization-access/${organizationId}/invitations`,
      payload,
    );
  }

  createOwnerInvitation(
    organizationId: string,
    payload: Omit<CreateOrganizationInvitationPayload, 'roleId' | 'branchId'>,
  ): Observable<OrganizationInvitationResponse> {
    return this.http.post<OrganizationInvitationResponse>(
      `/api/v1/admin/organizations/${organizationId}/owner-invitation`,
      payload,
    );
  }

  addExistingOwner(
    organizationId: string,
    email: string,
  ): Observable<OrganizationStaffAssignment> {
    return this.http.post<OrganizationStaffAssignment>(
      `/api/v1/organizations/${organizationId}/existing-owner`,
      { email },
    );
  }

  acceptInvitation(invitationId: string, token: string, password: string): Observable<void> {
    return this.http.post<void>('/api/v1/invitations/accept', {
      invitationId,
      token,
      password,
    });
  }
}
