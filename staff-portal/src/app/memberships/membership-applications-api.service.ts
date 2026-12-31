import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export enum MembershipApplicationStatus {
  Draft = 0,
  Submitted = 1,
  Eligible = 2,
  MoreInformationRequired = 3,
  EligibilityRejected = 4,
  Approved = 5,
  Rejected = 6,
}

export enum MembershipApplicationDecision {
  Approved = 0,
  Rejected = 1,
}

export enum MembershipEligibilityDecision {
  Eligible = 0,
  NotEligible = 1,
  MoreInformationRequired = 2,
}

export interface MembershipApplication {
  id: string;
  customerId: string;
  applicationNumber: string;
  status: MembershipApplicationStatus;
  submittedAt: string | null;
  submittedByUserId: string | null;
  reviewedByUserId: string | null;
  reviewedByDisplayName: string | null;
  reviewedAt: string | null;
  reviewNotes: string | null;
  finalReviewedByUserId: string | null;
  finalReviewedByDisplayName: string | null;
  finalReviewedAt: string | null;
  finalReviewNotes: string | null;
  createdAt: string;
}

@Injectable({ providedIn: 'root' })
export class MembershipApplicationsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/membership-applications';

  list(): Observable<MembershipApplication[]> {
    return this.http.get<MembershipApplication[]>(this.baseUrl);
  }

  listPage(
    page: number,
    pageSize: number,
    customerId?: string,
  ): Observable<PagedResult<MembershipApplication>> {
    return this.http.get<PagedResult<MembershipApplication>>(`${this.baseUrl}/paged`, {
      params: { page, pageSize, ...(customerId ? { customerId } : {}) },
    });
  }

  create(customerId: string): Observable<MembershipApplication> {
    return this.http.post<MembershipApplication>(this.baseUrl, { customerId });
  }

  submit(id: string): Observable<MembershipApplication> {
    return this.http.post<MembershipApplication>(`${this.baseUrl}/${id}/submit`, {});
  }

  review(
    id: string,
    decision: MembershipEligibilityDecision,
    notes: string | null,
  ): Observable<MembershipApplication> {
    return this.http.post<MembershipApplication>(`${this.baseUrl}/${id}/review`, {
      decision,
      notes,
    });
  }

  recordFinalDecision(
    id: string,
    decision: MembershipApplicationDecision,
    notes: string | null,
  ): Observable<MembershipApplication> {
    return this.http.post<MembershipApplication>(`${this.baseUrl}/${id}/final-decision`, {
      decision,
      notes,
    });
  }
}
