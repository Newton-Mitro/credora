import { HttpClient, HttpParams } from '@angular/common/http';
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
  status: number;
}

export interface PayrollRun {
  id: string;
  branchId: string | null;
  reference: string;
  currencyCode: string | null;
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

export interface PayrollRunSalaryLine {
  id: string;
  employeeId: string;
  employeeNumber: string;
  employeeName: string;
  salaryEffectiveFrom: string;
  basicPay: number;
  housingAllowance: number;
  transportAllowance: number;
  medicalAllowance: number;
  otherAllowances: number;
  allowances: number;
  pensionDeduction: number;
  taxDeduction: number;
  loanDeduction: number;
  otherDeductions: number;
  deductions: number;
  grossPay: number;
  netPay: number;
  currencyCode: string;
}

export interface PayrollRunCalculationBasis {
  payrollRunId: string;
  snapshotAvailable: boolean;
  description: string | null;
  lines: PayrollRunSalaryLine[];
}

export enum AttendanceStatus {
  Present = 0,
  Late = 1,
  Absent = 2,
  Leave = 3,
  Holiday = 4,
}

export enum EmployeeStatus {
  Active = 0,
  OnLeave = 1,
  Separated = 2,
}

export interface AttendanceRecord {
  id: string;
  employeeId: string;
  workDate: string;
  status: AttendanceStatus;
  notes: string | null;
}

export interface SalaryStructure {
  id: string;
  employeeId: string;
  basicPay: number;
  housingAllowance: number;
  transportAllowance: number;
  medicalAllowance: number;
  otherAllowances: number;
  pensionDeduction: number;
  taxDeduction: number;
  loanDeduction: number;
  otherDeductions: number;
  currencyCode: string;
  effectiveFrom: string;
}

export interface EmployeeLeaveType {
  id: string;
  code: string;
  name: string;
  isPaid: boolean;
  tracksBalance: boolean;
  annualEntitlementDays: number;
  carryoverCapDays: number;
  isActive: boolean;
}

export interface LeaveCalendarHoliday {
  id: string;
  date: string;
  name: string;
}

export interface EmployeeLeaveCalendar {
  workingDaysMask: number;
  holidays: LeaveCalendarHoliday[];
}

export interface EmployeeLeaveOption {
  id: string;
  employeeNumber: string;
  displayName: string;
}

export interface EmployeeLeaveRequest {
  id: string;
  employeeId: string;
  employeeNumber: string;
  employeeName: string;
  leaveTypeId: string;
  leaveTypeName: string;
  startDate: string;
  endDate: string;
  daysRequested: number;
  reason: string;
  status: 'Submitted' | 'Approved' | 'Rejected' | 'Withdrawn';
  submittedById: string;
  submittedAt: string;
  resolvedById: string | null;
  resolvedAt: string | null;
  resolutionNotes: string | null;
  isHalfDay: boolean;
  notificationWarning: string | null;
  canWithdraw: boolean;
}

export interface EmployeeTeamLeaveCalendarEntry {
  id: string;
  employeeName: string;
  leaveTypeName: string;
  startDate: string;
  endDate: string;
  daysRequested: number;
  isHalfDay: boolean;
}

export interface EmployeeLeaveBalance {
  employeeId: string;
  employeeNumber: string;
  employeeName: string;
  leaveTypeId: string;
  leaveTypeName: string;
  isPaid: boolean;
  tracksBalance: boolean;
  leaveYear: number;
  annualEntitlementDays: number;
  accruedDays: number;
  carryoverDays: number;
  approvedDays: number;
  pendingDays: number;
  availableDays: number;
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

  attendance(): Observable<AttendanceRecord[]> {
    return this.http.get<AttendanceRecord[]>(`${this.baseUrl}/attendance`);
  }

  createAttendance(payload: {
    employeeId: string;
    workDate: string;
    status: AttendanceStatus;
    notes: string | null;
  }): Observable<AttendanceRecord> {
    return this.http.post<AttendanceRecord>(`${this.baseUrl}/attendance`, payload);
  }

  salaryStructures(): Observable<SalaryStructure[]> {
    return this.http.get<SalaryStructure[]>(`${this.baseUrl}/salary-structures`);
  }

  createSalaryStructure(payload: {
    employeeId: string;
    basicPay: string;
    housingAllowance: string;
    transportAllowance: string;
    medicalAllowance: string;
    otherAllowances: string;
    pensionDeduction: string;
    taxDeduction: string;
    loanDeduction: string;
    otherDeductions: string;
    effectiveFrom: string;
  }): Observable<SalaryStructure> {
    return this.http.post<SalaryStructure>(`${this.baseUrl}/salary-structures`, payload);
  }

  payrollRuns(): Observable<PayrollRun[]> {
    return this.http.get<PayrollRun[]>(`${this.baseUrl}/payroll-runs`);
  }

  payrollRunCalculationBasis(id: string): Observable<PayrollRunCalculationBasis> {
    return this.http.get<PayrollRunCalculationBasis>(
      `${this.baseUrl}/payroll-runs/${id}/calculation-basis`,
    );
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

  leaveTypes(): Observable<EmployeeLeaveType[]> {
    return this.http.get<EmployeeLeaveType[]>(`${this.baseUrl}/leaves/types`);
  }

  createLeaveType(payload: Omit<EmployeeLeaveType, 'id'>): Observable<EmployeeLeaveType> {
    return this.http.post<EmployeeLeaveType>(`${this.baseUrl}/leaves/types`, payload);
  }

  updateLeaveType(id: string, payload: Omit<EmployeeLeaveType, 'id'>): Observable<EmployeeLeaveType> {
    return this.http.put<EmployeeLeaveType>(`${this.baseUrl}/leaves/types/${id}`, payload);
  }

  leaveEmployees(): Observable<EmployeeLeaveOption[]> {
    return this.http.get<EmployeeLeaveOption[]>(`${this.baseUrl}/leaves/employees`);
  }

  leaveCalendar(): Observable<EmployeeLeaveCalendar> {
    return this.http.get<EmployeeLeaveCalendar>(`${this.baseUrl}/leaves/calendar`);
  }

  teamLeaveCalendar(year: number, month: number): Observable<EmployeeTeamLeaveCalendarEntry[]> {
    const params = new HttpParams().set('year', year).set('month', month);
    return this.http.get<EmployeeTeamLeaveCalendarEntry[]>(
      `${this.baseUrl}/leaves/team-calendar`,
      { params },
    );
  }

  saveLeaveCalendar(workingDaysMask: number): Observable<EmployeeLeaveCalendar> {
    return this.http.put<EmployeeLeaveCalendar>(`${this.baseUrl}/leaves/calendar`, { workingDaysMask });
  }

  addLeaveHoliday(date: string, name: string): Observable<LeaveCalendarHoliday> {
    return this.http.post<LeaveCalendarHoliday>(`${this.baseUrl}/leaves/calendar/holidays`, { date, name });
  }

  removeLeaveHoliday(id: string): Observable<void> {
    return this.http.delete<void>(`${this.baseUrl}/leaves/calendar/holidays/${id}`);
  }

  employeeLeaveRequests(): Observable<EmployeeLeaveRequest[]> {
    return this.http.get<EmployeeLeaveRequest[]>(`${this.baseUrl}/leaves/requests`);
  }

  employeeLeaveBalances(employeeId?: string): Observable<EmployeeLeaveBalance[]> {
    const params = employeeId ? new HttpParams().set('employeeId', employeeId) : new HttpParams();
    return this.http.get<EmployeeLeaveBalance[]>(`${this.baseUrl}/leaves/balances`, { params });
  }

  submitEmployeeLeave(payload: {
    employeeId: string | null;
    leaveTypeId: string;
    startDate: string;
    endDate: string;
    reason: string;
    isHalfDay: boolean;
  }): Observable<EmployeeLeaveRequest> {
    return this.http.post<EmployeeLeaveRequest>(`${this.baseUrl}/leaves/requests`, payload);
  }

  approveEmployeeLeave(id: string, notes: string): Observable<EmployeeLeaveRequest> {
    return this.http.post<EmployeeLeaveRequest>(`${this.baseUrl}/leaves/requests/${id}/approve`, { notes });
  }

  rejectEmployeeLeave(id: string, notes: string): Observable<EmployeeLeaveRequest> {
    return this.http.post<EmployeeLeaveRequest>(`${this.baseUrl}/leaves/requests/${id}/reject`, { notes });
  }

  withdrawEmployeeLeave(id: string): Observable<EmployeeLeaveRequest> {
    return this.http.post<EmployeeLeaveRequest>(`${this.baseUrl}/leaves/requests/${id}/withdraw`, {});
  }
}
