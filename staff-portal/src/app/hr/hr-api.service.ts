import { HttpClient } from '@angular/common/http';
import { inject, Injectable } from '@angular/core';
import { Observable } from 'rxjs';

export interface Employee {
  id: string;
  employeeNumber: string;
  displayName: string;
  userId: string | null;
  email: string | null;
  phone: string | null;
  joinedOn: string | null;
  branchId: string | null;
  separatedOn: string | null;
  status: string;
}

export interface PayrollRun {
  id: string;
  branchId: string | null;
  reference: string;
  periodStart: string;
  periodEnd: string;
  status: string;
  grossPay: string;
  deductions: string;
  netPay: string;
  submittedById: string | null;
  resolvedAt: string | null;
  resolutionNotes: string | null;
}

@Injectable({ providedIn: 'root' })
export class HrApiService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = '/api/v1/hr';

  employees(): Observable<Employee[]> {
    return this.http.get<Employee[]>(`${this.baseUrl}/employees`);
  }

  createEmployee(payload: {
    employeeNumber: string;
    displayName: string;
    userId: string | null;
    email: string | null;
    phone: string | null;
    joinedOn: string | null;
    branchId: string | null;
  }): Observable<Employee> {
    return this.http.post<Employee>(`${this.baseUrl}/employees`, payload);
  }

  payrollRuns(): Observable<PayrollRun[]> {
    return this.http.get<PayrollRun[]>(`${this.baseUrl}/payroll-runs`);
  }

  createPayrollRun(payload: {
    periodStart: string;
    periodEnd: string;
    idempotencyKey: string;
    notes: string | null;
    branchId: string | null;
  }): Observable<PayrollRun> {
    return this.http.post<PayrollRun>(`${this.baseUrl}/payroll-runs`, payload);
  }

  submitPayroll(id: string): Observable<PayrollRun> {
    return this.http.post<PayrollRun>(`${this.baseUrl}/payroll-runs/${id}/submit`, {});
  }

  approvePayroll(id: string, notes: string): Observable<PayrollRun> {
    return this.http.post<PayrollRun>(`${this.baseUrl}/payroll-runs/${id}/approve`, { notes });
  }

  rejectPayroll(id: string, notes: string): Observable<PayrollRun> {
    return this.http.post<PayrollRun>(`${this.baseUrl}/payroll-runs/${id}/reject`, { notes });
  }
}
