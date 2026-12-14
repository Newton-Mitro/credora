import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { SelectFieldComponent, SelectFieldOption } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { BranchBusinessDay, BranchBusinessDaysApiService } from './branch-business-days-api.service';
import { TellerSessionsApiService } from './teller-sessions-api.service';

@Component({
  selector: 'app-teller-session-open-page',
  imports: [FormsModule, RouterLink, SelectFieldComponent, TextFieldComponent],
  templateUrl: './teller-session-open-page.component.html',
})
export class TellerSessionOpenPageComponent {
  private readonly auth = inject(AuthService);
  private readonly businessDaysApi = inject(BranchBusinessDaysApiService);
  private readonly api = inject(TellerSessionsApiService);
  private readonly router = inject(Router);
  protected readonly canOpen = this.auth.hasActiveOrganizationPermission('branches.teller-sessions.open');
  protected readonly assignedBranchId = this.auth.activeOrganizationBranchId();
  protected readonly canOverrideBranch = this.auth.hasActiveOrganizationPermission('branches.manage');
  protected readonly openBusinessDays = signal<BranchBusinessDay[]>([]);
  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly openBusinessDayOptions = computed<SelectFieldOption[]>(() =>
    this.openBusinessDays().map((day) => ({
      value: day.id,
      label: `${day.branchCode} — ${day.branchName} · ${day.businessDate}`,
    })),
  );
  protected selectedBusinessDayId = '';
  protected openingCash = '0';

  constructor() {
    if (!this.canOpen) {
      this.loading.set(false);
      return;
    }
    if (!this.canOverrideBranch && !this.assignedBranchId) {
      this.loading.set(false);
      this.errorMessage.set('Assign a branch to this staff member before opening a teller session.');
      return;
    }

    this.businessDaysApi.listPage(
      1,
      100,
      !this.canOverrideBranch ? this.assignedBranchId ?? '' : '',
    ).pipe(finalize(() => this.loading.set(false))).subscribe({
      next: (result) => {
        const openDays = result.items.filter((day) => !day.isClosed);
        this.openBusinessDays.set(openDays);
        if (this.assignedBranchId && !this.canOverrideBranch) {
          this.selectedBusinessDayId = openDays.find((day) => day.branchId === this.assignedBranchId)?.id ?? '';
        }
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected open(form: NgForm): void {
    if (form.invalid || !this.selectedBusinessDayId || this.saving()) {
      form.control.markAllAsTouched();
      if (!this.selectedBusinessDayId) {
        this.errorMessage.set('Choose an open branch business day.');
      }
      return;
    }

    this.saving.set(true);
    this.errorMessage.set(null);
    this.api.open(this.selectedBusinessDayId, this.openingCash.trim())
      .pipe(finalize(() => this.saving.set(false)))
      .subscribe({
        next: () => this.router.navigate(['/branches/teller-sessions'], {
          state: { successMessage: 'Teller session opened.' },
        }),
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse && typeof error.error === 'string') {
      return error.error;
    }
    return 'Teller session could not be opened.';
  }
}
