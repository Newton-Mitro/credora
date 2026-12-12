import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { FormsModule, NgForm } from '@angular/forms';
import { Router } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { PaginationComponent } from '../shared/pagination.component';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { ChartAccountType, ChartOfAccount, ChartOfAccountsApiService } from '../accounting/chart-of-accounts-api.service';
import { Branch, BranchesApiService, CreateBranchPayload } from './branches-api.service';

@Component({
  selector: 'app-branches-page',
  imports: [FormsModule, RouterLink, PaginationComponent, SelectFieldComponent],
  templateUrl: './branches-page.component.html',
})
export class BranchesPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(BranchesApiService);
  private readonly accountsApi = inject(ChartOfAccountsApiService);
  private readonly router = inject(Router);
  protected readonly branches = signal<Branch[]>([]);
  protected readonly page = signal(1);
  protected readonly pageSize = DEFAULT_PAGE_SIZE;
  protected readonly totalCount = signal(0);
  protected readonly loading = signal(true);
  protected readonly creating = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly canManage = signal(
    this.auth.hasActiveOrganizationPermission('branches.manage'),
  );
  protected readonly canConfigureCashAccounts = signal(
    this.auth.hasActiveOrganizationPermission('branches.manage') &&
      (this.auth.hasActiveOrganizationPermission('accounting.chart-of-accounts.read') ||
        this.auth.hasActiveOrganizationPermission('accounting.chart-of-accounts.manage')),
  );
  protected readonly cashAccounts = signal<ChartOfAccount[]>([]);
  protected readonly cashAccountOptions = computed(() => [
    { value: '', label: 'Not configured' },
    ...this.cashAccounts().map((account) => ({
      value: account.id,
      label: `${account.code} — ${account.name}`,
    })),
  ]);
  protected readonly cashAccountDrafts: Record<string, string> = {};
  protected readonly cashAccountSavingId = signal<string | null>(null);
  protected draft = { code: '', name: '', address: '', phone: '', cashAccountId: '' };

  constructor() {
    this.load();
    this.loadCashAccounts();
  }

  protected load(): void {
    this.loading.set(true);
    this.errorMessage.set(null);
    this.api.listPage(this.page(), this.pageSize).pipe(finalize(() => this.loading.set(false))).subscribe({
      next: (result) => {
        this.branches.set(result.items);
        this.totalCount.set(result.totalCount);
        for (const branch of result.items) {
          this.cashAccountDrafts[branch.id] = branch.cashAccountId ?? '';
        }
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected changePage(page: number): void {
    this.page.set(page);
    this.load();
  }

  protected create(form: NgForm): void {
    if (form.invalid || this.creating()) {
      form.control.markAllAsTouched();
      return;
    }
    const payload: CreateBranchPayload = {
      code: this.draft.code.trim().toUpperCase(),
      name: this.draft.name.trim(),
      address: this.optional(this.draft.address),
      phone: this.optional(this.draft.phone),
      cashAccountId: this.draft.cashAccountId || null,
    };
    this.creating.set(true);
    this.errorMessage.set(null);
    this.api.create(payload).pipe(finalize(() => this.creating.set(false))).subscribe({
      next: (branch) => {
        this.branches.update((items) => [...items, branch].sort((a, b) => a.name.localeCompare(b.name)));
        this.draft = { code: '', name: '', address: '', phone: '', cashAccountId: '' };
        form.resetForm(this.draft);
        void this.router.navigateByUrl('/branches/index');
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected saveCashAccount(branch: Branch): void {
    if (!this.canConfigureCashAccounts() || this.cashAccountSavingId()) return;
    this.cashAccountSavingId.set(branch.id);
    this.errorMessage.set(null);
    this.api.setCashAccount(branch.id, this.cashAccountDrafts[branch.id] || null)
      .pipe(finalize(() => this.cashAccountSavingId.set(null)))
      .subscribe({
        next: (updated) => {
          this.branches.update((items) => items.map((item) => item.id === updated.id ? updated : item));
        },
        error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
      });
  }

  private loadCashAccounts(): void {
    if (!this.canConfigureCashAccounts()) return;
    this.accountsApi.list().subscribe({
      next: (accounts) => this.cashAccounts.set(accounts.filter((account) =>
        account.accountType === ChartAccountType.Asset && account.allowDirectPosting && account.isActive)),
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  private optional(value: string): string | null {
    return value.trim() || null;
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      return typeof error.error === 'string' ? error.error : 'Branch data could not be loaded or saved.';
    }
    return 'Branch data could not be loaded or saved.';
  }
}
