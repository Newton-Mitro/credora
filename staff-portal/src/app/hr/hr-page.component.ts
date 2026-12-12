import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { Employee, HrApiService, PayrollRun } from './hr-api.service';

@Component({
  selector: 'app-hr-page',
  imports: [FormsModule],
  templateUrl: './hr-page.component.html',
})
export class HrPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(HrApiService);
  protected readonly employees = signal<Employee[]>([]);
  protected readonly payrollRuns = signal<PayrollRun[]>([]);
  protected readonly activeSection = signal<'employees' | 'payroll'>('employees');
  protected readonly isLoading = signal(false);
  protected readonly isSaving = signal(false);
  protected readonly error = signal<string | null>(null);
  protected readonly success = signal<string | null>(null);
  protected readonly canManage = computed(() =>
    this.auth.hasActiveOrganizationPermission('hr.manage'),
  );
  protected readonly canPayrollManage = computed(() =>
    this.auth.hasActiveOrganizationPermission('hr.payroll.manage'),
  );
  protected readonly canPayrollApprove = computed(() =>
    this.auth.hasActiveOrganizationPermission('hr.payroll.approve'),
  );
  protected readonly canRead = computed(() =>
    this.canManage() || this.canPayrollManage() ||
    this.canPayrollApprove() || this.auth.hasActiveOrganizationPermission('hr.read'),
  );
  protected employeeDraft = {
    employeeNumber: '',
    displayName: '',
    email: '',
    phone: '',
    joinedOn: '',
  };
  protected payrollDraft = { periodStart: '', periodEnd: '', notes: '' };

  constructor() {
    effect(() => {
      const organizationId = this.auth.activeOrganizationId();
      if (organizationId && this.canRead()) this.load();
      else {
        this.employees.set([]);
        this.payrollRuns.set([]);
      }
    });
  }

  protected setSection(section: 'employees' | 'payroll'): void {
    this.activeSection.set(section);
  }

  protected saveEmployee(): void {
    if (!this.canManage() || this.isSaving()) return;
    this.isSaving.set(true);
    this.error.set(null);
    this.success.set(null);
    this.api.createEmployee({
      employeeNumber: this.employeeDraft.employeeNumber,
      displayName: this.employeeDraft.displayName,
      userId: null,
      email: this.employeeDraft.email || null,
      phone: this.employeeDraft.phone || null,
      joinedOn: this.employeeDraft.joinedOn || null,
    }).pipe(finalize(() => this.isSaving.set(false))).subscribe({
      next: (employee) => {
        this.employees.update((items) => [...items, employee].sort((a, b) => a.displayName.localeCompare(b.displayName)));
        this.employeeDraft = { employeeNumber: '', displayName: '', email: '', phone: '', joinedOn: '' };
        this.success.set('Employee created.');
      },
      error: (error) => this.error.set(this.describeError(error)),
    });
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
    }).pipe(finalize(() => this.isSaving.set(false))).subscribe({
      next: (run) => {
        this.payrollRuns.update((items) => [run, ...items]);
        this.payrollDraft = { periodStart: '', periodEnd: '', notes: '' };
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

  private load(): void {
    this.isLoading.set(true);
    this.api.employees().subscribe({
      next: (employees) => this.employees.set(employees),
      error: (error) => this.error.set(this.describeError(error)),
    });
    this.api.payrollRuns().subscribe({
      next: (runs) => this.payrollRuns.set(runs),
      error: (error) => this.error.set(this.describeError(error)),
      complete: () => this.isLoading.set(false),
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
}
