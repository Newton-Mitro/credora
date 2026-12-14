import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { BranchOptionsService } from '../shared/branch-options.service';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { Employee, HrApiService, PayrollRun } from './hr-api.service';

@Component({
  selector: 'app-hr-page',
  imports: [FormsModule, RouterLink, SelectFieldComponent, TextFieldComponent],
  templateUrl: './hr-page.component.html',
})
export class HrPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(HrApiService);
  private readonly route = inject(ActivatedRoute);
  protected readonly branchOptions = inject(BranchOptionsService);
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
  protected readonly canReadEmployees = computed(() =>
    this.canManage() || this.auth.hasActiveOrganizationPermission('hr.read'),
  );
  protected readonly canReadPayroll = computed(() =>
    this.canReadEmployees() || this.canPayrollManage() || this.canPayrollApprove(),
  );
  protected readonly canRead = computed(() =>
    this.activeSection() === 'employees' ? this.canReadEmployees() : this.canReadPayroll(),
  );
  protected payrollDraft = {
    periodStart: '',
    periodEnd: '',
    notes: '',
    branchId: this.branchOptions.assignedBranchId(),
  };

  constructor() {
    if (this.route.snapshot.data['section'] === 'payroll') {
      this.activeSection.set('payroll');
    } else {
      const successMessage = window.history.state?.successMessage;
      if (typeof successMessage === 'string') this.success.set(successMessage);
    }
    effect(() => {
      const organizationId = this.auth.activeOrganizationId();
      this.branchOptions.load();
      if (organizationId && this.canRead()) this.load();
      else {
        this.employees.set([]);
        this.payrollRuns.set([]);
      }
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

  private load(): void {
    this.isLoading.set(true);
    if (this.activeSection() === 'employees') {
      this.api.employees().pipe(finalize(() => this.isLoading.set(false))).subscribe({
        next: (employees) => this.employees.set(employees),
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
}
