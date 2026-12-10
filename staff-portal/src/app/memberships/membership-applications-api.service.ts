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

export enum ShareSubscriptionStatus {
  PendingApproval = 0,
  Approved = 1,
  Rejected = 2,
}

export enum ShareSubscriptionDecision {
  Approved = 0,
  Rejected = 1,
}

export interface ShareSubscription {
  id: string;
  membershipApplicationId: string;
  shareProductId: string;
  shareProductCode: string;
  shareProductName: string;
  shareClass: string;
  units: number;
  unitValue: number;
  totalValue: number;
  currencyCode: string;
  status: ShareSubscriptionStatus;
  requestedByUserId: string;
  createdAt: string;
  decidedByUserId: string | null;
  decidedAt: string | null;
  decisionNotes: string | null;
}

export interface MembershipApplication {
  id: string;
  customerId: string;
  applicationNumber: string;
  status: MembershipApplicationStatus;
  submittedAt: string | null;
  submittedByUserId: string | null;
  reviewedByUserId: string | null;
  reviewedAt: string | null;
  reviewNotes: string | null;
  finalReviewedByUserId: string | null;
  finalReviewedAt: string | null;
  finalReviewNotes: string | null;
  createdAt: string;
  shareSubscriptions: ShareSubscription[];
}

@Injectable({ providedIn: 'root' })
export class MembershipApplicationsApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/membership-applications';

  list(): Observable<MembershipApplication[]> {
    return this.http.get<MembershipApplication[]>(this.baseUrl);
  }

  listPage(page: number, pageSize: number): Observable<PagedResult<MembershipApplication>> {
    return this.http.get<PagedResult<MembershipApplication>>(`${this.baseUrl}/paged`, {
      params: { page, pageSize },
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

  requestShareSubscription(
    id: string,
    shareProductId: string,
    units: number,
  ): Observable<ShareSubscription> {
    return this.http.post<ShareSubscription>(`${this.baseUrl}/${id}/share-subscriptions`, {
      shareProductId,
      units,
    });
  }

  decideShareSubscription(
    applicationId: string,
    subscriptionId: string,
    decision: ShareSubscriptionDecision,
    notes: string,
  ): Observable<ShareSubscription> {
    return this.http.post<ShareSubscription>(
      `${this.baseUrl}/${applicationId}/share-subscriptions/${subscriptionId}/decision`,
      { decision, notes },
    );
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
