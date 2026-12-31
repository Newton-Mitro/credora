import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export interface Member {
  id: string;
  customerId: string;
  customerName: string;
  memberNumber: string;
  status: number;
  activatedAt: string | null;
}

export interface MemberCertificate {
  organizationName: string;
  organizationCode: string;
  organizationRegistrationNumber: string | null;
  organizationAddress: string | null;
  memberName: string;
  memberNumber: string;
  membershipActivatedAt: string | null;
  generatedAt: string;
  accounts: MemberCertificateAccount[];
}

export interface MemberCertificateAccount {
  accountType: string;
  accountReference: string;
  productName: string;
  currencyCode: string;
  currentBalance: number;
}

export interface MemberPortalAccountSummary {
  memberId: string;
  userId: string;
  isActive: boolean;
  userDisplayName: string | null;
}

@Injectable({ providedIn: 'root' })
export class MembersApiService {
  private readonly http = inject(HttpClient);

  list(): Observable<Member[]> {
    return this.http.get<Member[]>('/api/v1/members');
  }

  listPage(page: number, pageSize: number): Observable<PagedResult<Member>> {
    return this.http.get<PagedResult<Member>>('/api/v1/members/paged', {
      params: { page, pageSize },
    });
  }

  getCertificate(memberId: string): Observable<MemberCertificate> {
    return this.http.get<MemberCertificate>(`/api/v1/members/${memberId}/certificate`);
  }

  portalAccounts(): Observable<MemberPortalAccountSummary[]> {
    return this.http.get<MemberPortalAccountSummary[]>('/api/v1/members/portal-accounts');
  }

  provisionPortalAccount(memberId: string, userId: string): Observable<MemberPortalAccountSummary> {
    return this.http.post<MemberPortalAccountSummary>(
      `/api/v1/members/${memberId}/portal-account`,
      { userId },
    );
  }
}
