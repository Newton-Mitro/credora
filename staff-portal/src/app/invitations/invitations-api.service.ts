import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export interface OrganizationSummary {
  id: string;
  code: string;
  name: string;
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
}

export interface CreateOrganizationRolePayload {
  code: string;
  name: string;
  permissions: string[];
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

  listRoles(organizationId: string): Observable<OrganizationRoleSummary[]> {
    return this.http.get<OrganizationRoleSummary[]>(
      `/api/v1/admin/organizations/${organizationId}/roles`,
    );
  }

  createRole(
    organizationId: string,
    payload: CreateOrganizationRolePayload,
  ): Observable<OrganizationRoleSummary> {
    return this.http.post<OrganizationRoleSummary>(
      `/api/v1/admin/organizations/${organizationId}/roles`,
      payload,
    );
  }

  createInvitation(
    organizationId: string,
    payload: CreateOrganizationInvitationPayload,
  ): Observable<OrganizationInvitationResponse> {
    return this.http.post<OrganizationInvitationResponse>(
      `/api/v1/admin/organizations/${organizationId}/invitations`,
      payload,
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
