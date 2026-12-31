import { DOCUMENT } from '@angular/common';
import { HttpClient, HttpErrorResponse, HttpHeaders, HttpResponse } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { Observable, catchError, finalize, map, of, shareReplay, switchMap, tap, throwError } from 'rxjs';

interface AuthenticationResponse {
  accessToken: string;
  tokenType: string;
  expiresAt: string;
}

interface LoginResponse extends Partial<AuthenticationResponse> {
  requiresTwoFactor?: boolean;
  emailOtpAvailable?: boolean;
}

export type LoginOutcome =
  | { requiresTwoFactor: true; emailOtpAvailable: boolean }
  | { requiresTwoFactor: false; user: CurrentUser };

export interface OrganizationAccess {
  id: string;
  code: string;
  name: string;
  roleCode: string;
  roleCodes?: string[];
  branchId: string | null;
  branchCode?: string | null;
  branchName?: string | null;
  permissions: string[];
}

export interface CurrentUser {
  id: string;
  email: string;
  displayName: string;
  isPlatformAdministrator: boolean;
  organizations: OrganizationAccess[];
}

@Injectable({ providedIn: 'root' })
export class AuthService {
  private readonly document = inject(DOCUMENT);
  private readonly http = inject(HttpClient);
  private readonly accessToken = signal<string | null>(null);
  readonly currentUser = signal<CurrentUser | null>(null);
  readonly profilePhotoUrl = signal<string | null>(null);
  readonly profilePhotoError = signal<string | null>(null);
  readonly activeOrganizationId = signal<string | null>(null);
  private profilePhotoObjectUrl: string | null = null;
  private sessionInitialization: Observable<boolean> | null = null;
  private refreshInFlight: Observable<AuthenticationResponse> | null = null;

  login(
    email: string,
    password: string,
    authenticatorCode?: string,
    recoveryCode?: string,
    emailOtpCode?: string,
  ): Observable<LoginOutcome> {
    this.sessionInitialization = null;
    return this.http
      .post<LoginResponse>(
        '/api/v1/auth/login',
        { email, password, authenticatorCode, recoveryCode, emailOtpCode },
        { withCredentials: true },
      )
      .pipe(
        switchMap((response) => {
          if (response.requiresTwoFactor) {
            return of({
              requiresTwoFactor: true,
              emailOtpAvailable: response.emailOtpAvailable ?? false,
            } as const);
          }
          if (!response.accessToken) {
            return throwError(() => new Error('The authentication response did not contain an access token.'));
          }
          this.accessToken.set(response.accessToken);
          return this.loadCurrentUser().pipe(
            map((user) => ({ requiresTwoFactor: false, user }) as const),
          );
        }),
        catchError((error: unknown) => {
          this.clearSession();
          return throwError(() => error);
        }),
      );
  }

  requestEmailOtp(email: string, password: string): Observable<void> {
    return this.http
      .post<void>(
        '/api/v1/auth/mfa/email-otp/request',
        { email, password },
        { withCredentials: true },
      );
  }

  ensureSession(): Observable<boolean> {
    if (this.accessToken() && this.currentUser()) return of(true);
    if (this.sessionInitialization) return this.sessionInitialization;

    this.sessionInitialization = this.refreshAccessToken().pipe(
      switchMap(() => this.loadCurrentUser()),
      map(() => true),
      catchError((error: unknown) => {
        this.clearSession();
        return error instanceof HttpErrorResponse && error.status === 401
          ? of(false)
          : throwError(() => error);
      }),
      finalize(() => {
        this.sessionInitialization = null;
      }),
      shareReplay({ bufferSize: 1, refCount: false }),
    );
    return this.sessionInitialization;
  }

  refreshAccessToken(): Observable<AuthenticationResponse> {
    if (this.refreshInFlight) return this.refreshInFlight;

    let request: Observable<AuthenticationResponse>;
    request = this.http
      .post<AuthenticationResponse>('/api/v1/auth/refresh', {}, { withCredentials: true })
      .pipe(
        tap((response) => this.accessToken.set(response.accessToken)),
        finalize(() => {
          if (this.refreshInFlight === request) this.refreshInFlight = null;
        }),
        shareReplay({ bufferSize: 1, refCount: false }),
      );
    this.refreshInFlight = request;
    return request;
  }

  loadCurrentUser(): Observable<CurrentUser> {
    return this.http.get<CurrentUser>('/api/v1/auth/me').pipe(
      tap((user) => {
        this.currentUser.set(user);
        this.refreshProfilePhoto();
        const availableIds = new Set(user.organizations.map((organization) => organization.id));
        const storedId = this.document.defaultView?.sessionStorage.getItem('credora.organizationId') ?? null;
        const organizationId = storedId && availableIds.has(storedId)
          ? storedId
          : user.organizations[0]?.id ?? null;
        this.setActiveOrganization(organizationId);
      }),
    );
  }

  setAuthorizationHeaders(headers: HttpHeaders): HttpHeaders {
    const token = this.accessToken();
    const organizationId = this.activeOrganizationId();
    let result = token ? headers.set('Authorization', `Bearer ${token}`) : headers;
    if (organizationId) result = result.set('X-Organization-Id', organizationId);
    return result;
  }

  selectOrganization(organizationId: string): void {
    const isAssigned = this.currentUser()?.organizations.some((organization) => organization.id === organizationId);
    if (!isAssigned) throw new RangeError('The selected organization is not assigned to this user.');
    this.setActiveOrganization(organizationId);
  }

  hasActiveOrganizationPermission(permission: string): boolean {
    const organizationId = this.activeOrganizationId();
    return this.currentUser()?.organizations.some(
      (organization) => organization.id === organizationId && organization.permissions.includes(permission),
    ) ?? false;
  }

  activeOrganizationBranchId(): string | null {
    const organizationId = this.activeOrganizationId();
    return this.currentUser()?.organizations.find(
      (organization) => organization.id === organizationId,
    )?.branchId ?? null;
  }

  changePassword(currentPassword: string, newPassword: string): Observable<void> {
    return this.http.post<void>(
      '/api/v1/auth/change-password',
      { currentPassword, newPassword },
      { withCredentials: true },
    );
  }

  updateAccountProfile(displayName: string): Observable<void> {
    return this.http.put<void>('/api/v1/auth/profile', { displayName });
  }

  getProfilePhoto(): Observable<HttpResponse<Blob>> {
    return this.http.get('/api/v1/auth/profile/photo', {
      observe: 'response',
      responseType: 'blob',
    });
  }

  refreshProfilePhoto(): void {
    this.profilePhotoError.set(null);
    this.getProfilePhoto().subscribe({
      next: (response) => {
        const photo = response.body;
        if (!photo?.size) {
          this.clearProfilePhoto();
          return;
        }
        this.clearProfilePhoto();
        this.profilePhotoObjectUrl = URL.createObjectURL(photo);
        this.profilePhotoUrl.set(this.profilePhotoObjectUrl);
      },
      error: (error: unknown) => {
        if (error instanceof HttpErrorResponse && error.status === 404) {
          this.clearProfilePhoto();
          return;
        }
        this.profilePhotoError.set('The profile photo could not be loaded.');
      },
    });
  }

  clearProfilePhoto(): void {
    if (this.profilePhotoObjectUrl) URL.revokeObjectURL(this.profilePhotoObjectUrl);
    this.profilePhotoObjectUrl = null;
    this.profilePhotoUrl.set(null);
    this.profilePhotoError.set(null);
  }

  uploadProfilePhoto(photo: File): Observable<void> {
    const formData = new FormData();
    formData.append('photo', photo);
    return this.http.post<void>('/api/v1/auth/profile/photo', formData);
  }

  deleteProfilePhoto(): Observable<void> {
    return this.http.delete<void>('/api/v1/auth/profile/photo');
  }

  requestEmailChange(email: string, currentPassword: string): Observable<void> {
    return this.http.post<void>(
      '/api/v1/auth/profile/email-change',
      { email, currentPassword },
    );
  }

  confirmEmailChange(userId: string, email: string, token: string): Observable<void> {
    return this.http.post<void>(
      '/api/v1/auth/profile/email-change/confirm',
      { userId, email, token },
    );
  }

  logout(): Observable<void> {
    return this.http
      .post<void>('/api/v1/auth/logout', {}, { withCredentials: true })
      .pipe(finalize(() => this.clearSession()));
  }

  clearSession(): void {
    this.accessToken.set(null);
    this.currentUser.set(null);
    this.clearProfilePhoto();
    this.profilePhotoError.set(null);
    this.setActiveOrganization(null);
    this.sessionInitialization = null;
  }

  private setActiveOrganization(organizationId: string | null): void {
    this.activeOrganizationId.set(organizationId);
    const storage = this.document.defaultView?.sessionStorage;
    if (organizationId) storage?.setItem('credora.organizationId', organizationId);
    else storage?.removeItem('credora.organizationId');
  }
}
