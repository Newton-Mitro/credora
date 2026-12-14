import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';
import { PagedResult } from '../shared/pagination';

export enum CustomerType {
  Individual = 0,
  Organization = 1,
}

export enum CustomerAddressType {
  Present = 0,
  Permanent = 1,
  RegisteredOffice = 2,
  Other = 3,
}

export enum CustomerRelatedPartyType {
  FamilyMember = 0,
  Nominee = 1,
  Introducer = 2,
}

export enum CustomerActivityType {
  CustomerProfileCreated = 0,
  CustomerAddressAdded = 1,
  CustomerRelatedPartyAdded = 2,
  CustomerProfileUpdated = 3,
  CustomerAddressUpdated = 4,
  CustomerRelatedPartyUpdated = 5,
  KycReviewApproved = 6,
  KycReviewRejected = 7,
  KycReviewMoreInformationRequested = 8,
  CustomerDocumentUploaded = 9,
  CustomerDocumentDownloaded = 10,
  MembershipApplicationDraftCreated = 11,
  MembershipApplicationSubmitted = 12,
  MembershipApplicationApproved = 13,
  MembershipApplicationRejected = 14,
}

export enum CustomerStatus {
  PendingKyc = 0,
  Verified = 1,
  Rejected = 2,
  Suspended = 3,
}

export enum CustomerKycDecision {
  Approved = 0,
  Rejected = 1,
  MoreInformationRequired = 2,
}

export interface CustomerSummary {
  id: string;
  branchId: string | null;
  customerType: CustomerType;
  organizationName: string | null;
  firstName: string | null;
  lastName: string | null;
  email: string | null;
  phone: string | null;
  status: CustomerStatus;
  createdAt: string;
}

export interface CustomerIdentity {
  id: string;
  branchId: string | null;
  customerType: CustomerType;
  organizationName: string | null;
  firstName: string | null;
  lastName: string | null;
  dateOfBirth: string | null;
  nationalId: string | null;
  passportNumber: string | null;
  email: string | null;
  phone: string | null;
  address: string | null;
}

export interface CustomerKycReview {
  id: string;
  customerId: string;
  reviewerUserId: string;
  reviewerName: string | null;
  decision: CustomerKycDecision;
  evidenceSummary: string;
  notes: string | null;
  reviewedAt: string;
}

export interface CustomerAddress {
  id: string;
  customerId: string;
  addressType: CustomerAddressType;
  line1: string;
  line2: string | null;
  city: string;
  district: string | null;
  region: string | null;
  postalCode: string | null;
  countryCode: string;
  createdAt: string;
}

export interface CustomerRelatedParty {
  id: string;
  customerId: string;
  partyType: CustomerRelatedPartyType;
  name: string;
  relationship: string;
  email: string | null;
  phone: string | null;
  createdAt: string;
}

export interface CustomerDocument {
  id: string;
  customerId: string;
  title: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  createdAt: string;
}

export interface CustomerActivity {
  id: string;
  customerId: string;
  activityType: CustomerActivityType;
  occurredAt: string;
  actorUserId: string | null;
  actorName: string | null;
}

export interface CreateCustomerPayload {
  branchId: string | null;
  customerType: CustomerType;
  organizationName: string | null;
  firstName: string | null;
  lastName: string | null;
  dateOfBirth: string | null;
  nationalId: string | null;
  passportNumber: string | null;
  phone: string | null;
  email: string | null;
  address: string | null;
}

export interface UpdateCustomerPayload extends CreateCustomerPayload {}

export interface CreateCustomerAddressPayload {
  addressType: CustomerAddressType;
  line1: string;
  line2: string | null;
  city: string;
  district: string | null;
  region: string | null;
  postalCode: string | null;
  countryCode: string;
}

export interface CreateCustomerRelatedPartyPayload {
  partyType: CustomerRelatedPartyType;
  name: string;
  relationship: string;
  email: string | null;
  phone: string | null;
}

export interface CreateKycReviewPayload {
  decision: CustomerKycDecision;
  evidenceSummary: string;
  notes: string | null;
}

@Injectable({ providedIn: 'root' })
export class CustomersApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/customers';

  list(): Observable<CustomerSummary[]> {
    return this.http.get<CustomerSummary[]>(`${this.baseUrl}/summary`);
  }

  listPage(page: number, pageSize: number, search: string): Observable<PagedResult<CustomerSummary>> {
    return this.http.get<PagedResult<CustomerSummary>>(`${this.baseUrl}/paged`, {
      params: { page, pageSize, search },
    });
  }

  getById(customerId: string): Observable<CustomerSummary> {
    return this.http.get<CustomerSummary>(`${this.baseUrl}/${customerId}`);
  }

  getIdentity(customerId: string): Observable<CustomerIdentity> {
    return this.http.get<CustomerIdentity>(`${this.baseUrl}/${customerId}/identity`);
  }

  create(payload: CreateCustomerPayload): Observable<CustomerSummary> {
    return this.http.post<CustomerSummary>(this.baseUrl, payload);
  }

  update(customerId: string, payload: UpdateCustomerPayload): Observable<CustomerSummary> {
    return this.http.put<CustomerSummary>(`${this.baseUrl}/${customerId}`, payload);
  }

  listAddresses(customerId: string): Observable<CustomerAddress[]> {
    return this.http.get<CustomerAddress[]>(`${this.baseUrl}/${customerId}/addresses`);
  }

  addAddress(
    customerId: string,
    payload: CreateCustomerAddressPayload,
  ): Observable<CustomerAddress> {
    return this.http.post<CustomerAddress>(`${this.baseUrl}/${customerId}/addresses`, payload);
  }

  updateAddress(
    customerId: string,
    addressId: string,
    payload: CreateCustomerAddressPayload,
  ): Observable<CustomerAddress> {
    return this.http.put<CustomerAddress>(
      `${this.baseUrl}/${customerId}/addresses/${addressId}`,
      payload,
    );
  }

  listRelatedParties(customerId: string): Observable<CustomerRelatedParty[]> {
    return this.http.get<CustomerRelatedParty[]>(
      `${this.baseUrl}/${customerId}/related-parties`,
    );
  }

  addRelatedParty(
    customerId: string,
    payload: CreateCustomerRelatedPartyPayload,
  ): Observable<CustomerRelatedParty> {
    return this.http.post<CustomerRelatedParty>(
      `${this.baseUrl}/${customerId}/related-parties`,
      payload,
    );
  }

  updateRelatedParty(
    customerId: string,
    partyId: string,
    payload: CreateCustomerRelatedPartyPayload,
  ): Observable<CustomerRelatedParty> {
    return this.http.put<CustomerRelatedParty>(
      `${this.baseUrl}/${customerId}/related-parties/${partyId}`,
      payload,
    );
  }

  listActivity(customerId: string): Observable<CustomerActivity[]> {
    return this.http.get<CustomerActivity[]>(`${this.baseUrl}/${customerId}/activity`);
  }

  listDocuments(customerId: string): Observable<CustomerDocument[]> {
    return this.http.get<CustomerDocument[]>(`${this.baseUrl}/${customerId}/documents`);
  }

  uploadDocument(customerId: string, file: File, title = 'Profile photo'): Observable<CustomerDocument> {
    const formData = new FormData();
    formData.append('title', title);
    formData.append('file', file, file.name);
    return this.http.post<CustomerDocument>(
      `${this.baseUrl}/${customerId}/documents`,
      formData,
    );
  }

  downloadDocument(customerId: string, documentId: string): Observable<Blob> {
    return this.http.get(
      `${this.baseUrl}/${customerId}/documents/${documentId}/file`,
      { responseType: 'blob' },
    );
  }

  listKycReviews(customerId: string): Observable<CustomerKycReview[]> {
    return this.http.get<CustomerKycReview[]>(`${this.baseUrl}/${customerId}/kyc-reviews`);
  }

  createKycReview(
    customerId: string,
    payload: CreateKycReviewPayload,
  ): Observable<CustomerKycReview> {
    return this.http.post<CustomerKycReview>(
      `${this.baseUrl}/${customerId}/kyc-reviews`,
      payload,
    );
  }
}
