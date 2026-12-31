import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize, forkJoin } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { BranchOptionsService } from '../shared/branch-options.service';
import { IdentifierDisplayComponent } from '../shared/identifier-display.component';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import {
  AttendanceRecord,
  AttendanceStatus,
  Employee,
  EmployeeStatus,
  HrApiService,
  PayrollRunCalculationBasis,
  PayrollRun,
  SalaryStructure,
} from './hr-api.service';

@Component({
  selector: 'app-hr-page',
  imports: [FormsModule, IdentifierDisplayComponent, RouterLink, SelectFieldComponent, TextFieldComponent],
  templateUrl: './hr-page.component.html',
})
export class HrPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(HrApiService);
  private readonly route = inject(ActivatedRoute);
  protected readonly branchOptions = inject(BranchOptionsService);
  protected readonly employees = signal<Employee[]>([]);
  protected readonly attendanceRecords = signal<AttendanceRecord[]>([]);
  protected readonly salaryStructures = signal<SalaryStructure[]>([]);
  protected readonly payrollRuns = signal<PayrollRun[]>([]);
  protected readonly payrollCalculationBasis = signal<Record<string, PayrollRunCalculationBasis>>({});
  protected readonly payrollBasisErrors = signal<Record<string, string>>({});
  protected readonly loadingPayrollBasisIds = signal<Set<string>>(new Set());
  protected readonly expandedPayrollRunId = signal<string | null>(null);
  protected readonly activeSection = signal<
    'employees' | 'attendance' | 'salary-structures' | 'payroll'
  >('employees');
  protected readonly isLoading = signal(false);
  protected readonly isSaving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly success = signal<string | null>(null);
  protected readonly AttendanceStatus = AttendanceStatus;
  protected readonly attendanceStatuses = [
    { value: AttendanceStatus.Present, label: 'Present' },
    { value: AttendanceStatus.Late, label: 'Late' },
    { value: AttendanceStatus.Absent, label: 'Absent' },
    { value: AttendanceStatus.Leave, label: 'Leave' },
    { value: AttendanceStatus.Holiday, label: 'Holiday' },
  ];
  protected readonly employeeOptions = computed(() => this.employees().map((employee) => ({
    value: employee.id,
    label: `${employee.employeeNumber} — ${employee.displayName}`,
  })));
  protected readonly attendanceEmployeeOptions = computed(() =>
    this.employees()
      .filter((employee) => employee.status !== EmployeeStatus.Separated)
      .map((employee) => ({
        value: employee.id,
        label: `${employee.employeeNumber} — ${employee.displayName}`,
      })),
  );
  protected readonly canManage = computed(() =>
    this.auth.hasActiveOrganizationPermission('hr.manage'),
  );
  protected readonly canPayrollManage = computed(() =>
    this.auth.hasActiveOrganizationPermission('hr.payroll.manage'),
  );
  protected readonly canPayrollApprove = computed(() =>
    this.auth.hasActiveOrganizationPermission('hr.payroll.approve'),
  );
  protected readonly canReadEmployees = computed(() =>
    this.canManage() || this.auth.hasActiveOrganizationPermission('hr.read'),
  );
  protected readonly canReadPayroll = computed(() =>
    this.canReadEmployees() || this.canPayrollManage() || this.canPayrollApprove(),
  );
  protected readonly canRead = computed(() =>
    this.activeSection() === 'payroll' ? this.canReadPayroll() : this.canReadEmployees(),
  );
  protected attendanceDraft = {
    employeeId: '',
    workDate: this.todayLocal(),
    status: AttendanceStatus.Present,
    notes: '',
  };
  protected salaryDraft = {
    employeeId: '',
    basicPay: '',
    housingAllowance: '0',
    transportAllowance: '0',
    medicalAllowance: '0',
    otherAllowances: '0',
    pensionDeduction: '0',
    taxDeduction: '0',
    loanDeduction: '0',
    otherDeductions: '0',
    effectiveFrom: this.todayLocal(),
  };
  protected payrollDraft = {
    periodStart: '',
    periodEnd: '',
    notes: '',
    branchId: this.branchOptions.assignedBranchId(),
  };

  constructor() {
    const section = this.route.snapshot.data['section'];
    if (section === 'payroll' || section === 'attendance' || section === 'salary-structures') {
      this.activeSection.set(section);
    }
    const successMessage = window.history.state?.successMessage;
    if (typeof successMessage === 'string') this.success.set(successMessage);
    effect(() => {
      const organizationId = this.auth.activeOrganizationId();
      this.branchOptions.load();
      this.payrollCalculationBasis.set({});
      this.payrollBasisErrors.set({});
      this.loadingPayrollBasisIds.set(new Set());
      this.expandedPayrollRunId.set(null);
      if (organizationId && this.canRead()) this.load();
      else {
        this.employees.set([]);
        this.attendanceRecords.set([]);
        this.salaryStructures.set([]);
        this.payrollRuns.set([]);
      }
    });
  }

  protected saveAttendance(form: NgForm): void {
    if (form.invalid || !this.canManage() || this.isSaving()) {
      form.control.markAllAsTouched();
      return;
    }
    this.isSaving.set(true);
    this.error.set(null);
    this.success.set(null);
    this.api.createAttendance({
      employeeId: this.attendanceDraft.employeeId,
      workDate: this.attendanceDraft.workDate,
      status: this.attendanceDraft.status,
      notes: this.attendanceDraft.notes.trim() || null,
    }).pipe(finalize(() => this.isSaving.set(false))).subscribe({
      next: (record) => {
        this.attendanceRecords.update((records) =>
          [record, ...records].sort((a, b) => b.workDate.localeCompare(a.workDate)),
        );
        this.attendanceDraft = {
          employeeId: '',
          workDate: this.todayLocal(),
          status: AttendanceStatus.Present,
          notes: '',
        };
        form.resetForm(this.attendanceDraft);
        this.success.set('Attendance recorded.');
      },
      error: (error) => this.error.set(this.describeError(error)),
    });
  }

  protected saveSalaryStructure(form: NgForm): void {
    if (form.invalid || !this.canManage() || this.isSaving()) {
      form.control.markAllAsTouched();
      return;
    }
    this.isSaving.set(true);
    this.error.set(null);
    this.success.set(null);
    this.api.createSalaryStructure({
      employeeId: this.salaryDraft.employeeId,
      basicPay: this.salaryDraft.basicPay,
      housingAllowance: this.salaryDraft.housingAllowance || '0',
      transportAllowance: this.salaryDraft.transportAllowance || '0',
      medicalAllowance: this.salaryDraft.medicalAllowance || '0',
      otherAllowances: this.salaryDraft.otherAllowances || '0',
      pensionDeduction: this.salaryDraft.pensionDeduction || '0',
      taxDeduction: this.salaryDraft.taxDeduction || '0',
      loanDeduction: this.salaryDraft.loanDeduction || '0',
      otherDeductions: this.salaryDraft.otherDeductions || '0',
      effectiveFrom: this.salaryDraft.effectiveFrom,
    }).pipe(finalize(() => this.isSaving.set(false))).subscribe({
      next: (structure) => {
        this.salaryStructures.update((structures) =>
          [structure, ...structures].sort((a, b) =>
            b.effectiveFrom.localeCompare(a.effectiveFrom),
          ),
        );
        this.salaryDraft = {
          employeeId: '',
          basicPay: '',
          housingAllowance: '0',
          transportAllowance: '0',
          medicalAllowance: '0',
          otherAllowances: '0',
          pensionDeduction: '0',
          taxDeduction: '0',
          loanDeduction: '0',
          otherDeductions: '0',
          effectiveFrom: this.todayLocal(),
        };
        form.resetForm(this.salaryDraft);
        this.success.set('Salary structure recorded.');
      },
      error: (error) => this.error.set(this.describeError(error)),
    });
  }

  protected employeeName(employeeId: string): string {
    const employee = this.employees().find((item) => item.id === employeeId);
    return employee ? `${employee.employeeNumber} — ${employee.displayName}` : 'Unknown employee';
  }

  protected attendanceStatusLabel(status: AttendanceStatus): string {
    return this.attendanceStatuses.find((item) => item.value === status)?.label ?? 'Unknown';
  }

  protected employeeStatusLabel(status: EmployeeStatus): string {
    switch (status) {
      case EmployeeStatus.Active:
        return 'Active';
      case EmployeeStatus.OnLeave:
        return 'On leave';
      case EmployeeStatus.Separated:
        return 'Separated';
      default:
        return 'Unknown';
    }
  }

  protected savePayroll(): void {
    if (!this.canPayrollManage() || this.isSaving()) return;
    this.isSaving.set(true);
    this.error.set(null);
    this.success.set(null);
    this.api.createPayrollRun({
      periodStart: this.payrollDraft.periodStart,
      periodEnd: this.payrollDraft.periodEnd,
      idempotencyKey: crypto.randomUUID(),
      notes: this.payrollDraft.notes || null,
      branchId: this.payrollDraft.branchId,
    }).pipe(finalize(() => this.isSaving.set(false))).subscribe({
      next: (run) => {
        this.payrollRuns.update((items) => [run, ...items]);
        this.payrollDraft = {
          periodStart: '',
          periodEnd: '',
          notes: '',
          branchId: this.branchOptions.assignedBranchId(),
        };
        this.success.set('Payroll run created as draft.');
      },
      error: (error) => this.error.set(this.describeError(error)),
    });
  }

  protected submitPayroll(run: PayrollRun): void {
    this.api.submitPayroll(run.id).subscribe({
      next: (updated) => this.replaceRun(updated),
      error: (error) => this.error.set(this.describeError(error)),
    });
  }

  protected approvePayroll(run: PayrollRun): void {
    this.api.approvePayroll(run.id, 'Approved').subscribe({
      next: (updated) => this.replaceRun(updated),
      error: (error) => this.error.set(this.describeError(error)),
    });
  }

  protected rejectPayroll(run: PayrollRun): void {
    this.api.rejectPayroll(run.id, 'Rejected for review').subscribe({
      next: (updated) => this.replaceRun(updated),
      error: (error) => this.error.set(this.describeError(error)),
    });
  }

  protected togglePayrollBasis(runId: string): void {
    if (this.expandedPayrollRunId() === runId) {
      this.expandedPayrollRunId.set(null);
      return;
    }
    this.expandedPayrollRunId.set(runId);
    this.loadPayrollBasis(runId);
  }

  protected retryPayrollBasis(runId: string): void {
    this.loadPayrollBasis(runId);
  }

  private loadPayrollBasis(runId: string): void {
    if (this.payrollCalculationBasis()[runId] || this.loadingPayrollBasisIds().has(runId)) return;
    this.payrollBasisErrors.update((errors) => {
      const next = { ...errors };
      delete next[runId];
      return next;
    });
    this.loadingPayrollBasisIds.update((ids) => new Set(ids).add(runId));
    this.api.payrollRunCalculationBasis(runId).pipe(
      finalize(() => this.loadingPayrollBasisIds.update((ids) => {
        const next = new Set(ids);
        next.delete(runId);
        return next;
      })),
    ).subscribe({
      next: (basis) => this.payrollCalculationBasis.update((items) => ({
        ...items,
        [runId]: basis,
      })),
      error: (error) => this.payrollBasisErrors.update((errors) => ({
        ...errors,
        [runId]: this.describeError(error),
      })),
    });
  }

  private load(): void {
    this.isLoading.set(true);
    if (this.activeSection() === 'employees') {
      this.api.employees().pipe(finalize(() => this.isLoading.set(false))).subscribe({
        next: (employees) => this.employees.set(employees),
        error: (error) => this.error.set(this.describeError(error)),
      });
      return;
    }

    if (this.activeSection() === 'attendance') {
      forkJoin({
        employees: this.api.employees(),
        attendance: this.api.attendance(),
      }).pipe(finalize(() => this.isLoading.set(false))).subscribe({
        next: ({ employees, attendance }) => {
          this.employees.set(employees);
          this.attendanceRecords.set(attendance);
        },
        error: (error) => this.error.set(this.describeError(error)),
      });
      return;
    }

    if (this.activeSection() === 'salary-structures') {
      forkJoin({
        employees: this.api.employees(),
        salaryStructures: this.api.salaryStructures(),
      }).pipe(finalize(() => this.isLoading.set(false))).subscribe({
        next: ({ employees, salaryStructures }) => {
          this.employees.set(employees);
          this.salaryStructures.set(salaryStructures);
        },
        error: (error) => this.error.set(this.describeError(error)),
      });
      return;
    }

    this.api.payrollRuns().pipe(finalize(() => this.isLoading.set(false))).subscribe({
      next: (runs) => this.payrollRuns.set(runs),
      error: (error) => this.error.set(this.describeError(error)),
    });
  }

  private replaceRun(updated: PayrollRun): void {
    this.payrollRuns.update((runs) => runs.map((run) => run.id === updated.id ? updated : run));
  }

  private describeError(error: unknown): string {
    if (typeof error === 'object' && error !== null && 'error' in error) {
      const body = (error as { error?: unknown }).error;
      if (typeof body === 'string') return body;
      if (body && typeof body === 'object' && 'detail' in body) {
        const detail = (body as { detail?: unknown }).detail;
        if (typeof detail === 'string') return detail;
      }
    }
    return 'The HR operation could not be completed.';
  }

  private todayLocal(): string {
    const now = new Date();
    const month = String(now.getMonth() + 1).padStart(2, '0');
    const day = String(now.getDate()).padStart(2, '0');
    return `${now.getFullYear()}-${month}-${day}`;
  }
}
