import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export interface MfaStatus {
  isEnabled: boolean;
  emailOtpEnabled: boolean;
  canEnableEmailOtp: boolean;
}

export interface MfaSetup {
  sharedKey: string;
  otpAuthUri: string;
  accountName: string;
  issuer: string;
}

export interface MfaRecoveryCodes {
  recoveryCodes: string[];
}

@Injectable({ providedIn: 'root' })
export class MfaApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/auth/mfa';

  getStatus(): Observable<MfaStatus> {
    return this.http.get<MfaStatus>(`${this.baseUrl}/status`);
  }

  setup(password: string): Observable<MfaSetup> {
    return this.http.post<MfaSetup>(`${this.baseUrl}/setup`, { password });
  }

  enable(code: string): Observable<MfaRecoveryCodes> {
    return this.http.post<MfaRecoveryCodes>(`${this.baseUrl}/enable`, { code });
  }

  setEmailOtp(
    enabled: boolean,
    password: string,
    authenticatorCode?: string,
    recoveryCode?: string,
  ): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/email-otp`, {
      enabled,
      password,
      authenticatorCode,
      recoveryCode,
    });
  }

  disable(password: string, authenticatorCode?: string, recoveryCode?: string): Observable<void> {
    return this.http.post<void>(`${this.baseUrl}/disable`, {
      password,
      authenticatorCode,
      recoveryCode,
    });
  }

  regenerateRecoveryCodes(
    password: string,
    authenticatorCode?: string,
    recoveryCode?: string,
  ): Observable<MfaRecoveryCodes> {
    return this.http.post<MfaRecoveryCodes>(`${this.baseUrl}/recovery-codes`, {
      password,
      authenticatorCode,
      recoveryCode,
    });
  }
}
