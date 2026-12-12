import { HttpErrorResponse } from '@angular/common/http';
import { Component, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { CheckboxFieldComponent } from '../shared/forms/checkbox-field.component';
import { SelectFieldComponent, SelectFieldOption } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import {
  ChartAccountType,
  ChartOfAccount,
  ChartOfAccountsApiService,
  CreateChartOfAccountPayload,
  NormalBalance,
  UpdateChartOfAccountPayload,
} from './chart-of-accounts-api.service';

@Component({
  selector: 'app-chart-of-accounts-page',
  imports: [FormsModule, CheckboxFieldComponent, SelectFieldComponent, TextFieldComponent],
  templateUrl: './chart-of-accounts-page.component.html',
})
export class ChartOfAccountsPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(ChartOfAccountsApiService);
  protected readonly accounts = signal<ChartOfAccount[]>([]);
  protected readonly loading = signal(true);
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);
  protected readonly canManage = signal(
    this.auth.hasActiveOrganizationPermission('accounting.chart-of-accounts.manage'),
  );
  protected readonly editingId = signal<string | null>(null);
  protected readonly accountTypeOptions: readonly SelectFieldOption[] = [
    { value: ChartAccountType.Asset, label: 'Asset' },
    { value: ChartAccountType.Liability, label: 'Liability' },
    { value: ChartAccountType.Equity, label: 'Equity' },
    { value: ChartAccountType.Income, label: 'Income' },
    { value: ChartAccountType.Expense, label: 'Expense' },
  ];
  protected readonly normalBalanceOptions: readonly SelectFieldOption[] = [
    { value: NormalBalance.Debit, label: 'Debit' },
    { value: NormalBalance.Credit, label: 'Credit' },
  ];
  protected parentAccountOptions(): readonly SelectFieldOption[] {
    return [
      { value: '', label: 'No parent account' },
      ...this.accounts()
        .filter((account) =>
          account.isActive &&
          account.id !== this.editingId() &&
          account.accountType === this.draft.accountType,
        )
        .map((account) => ({
          value: account.id,
          label: `${account.code} — ${account.name}`,
        })),
    ];
  }
  protected draft = this.createEmptyDraft();

  constructor() {
    this.load();
  }

  protected load(): void {
    this.loading.set(true);
    this.errorMessage.set(null);
    this.api.list().pipe(finalize(() => this.loading.set(false))).subscribe({
      next: (accounts) => this.accounts.set(accounts),
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected save(form: NgForm): void {
    if (form.invalid || this.saving()) {
      form.control.markAllAsTouched();
      return;
    }

    const editingId = this.editingId();
    const parentAccountId = this.draft.parentAccountId || null;
    this.saving.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);

    const request = editingId
      ? this.api.update(editingId, {
        name: this.draft.name.trim(),
        accountType: this.draft.accountType,
        normalBalance: this.draft.normalBalance,
        parentAccountId,
        allowDirectPosting: this.draft.allowDirectPosting,
        isActive: this.draft.isActive,
      } satisfies UpdateChartOfAccountPayload)
      : this.api.create({
        code: this.draft.code.trim().toUpperCase(),
        name: this.draft.name.trim(),
        accountType: this.draft.accountType,
        normalBalance: this.draft.normalBalance,
        parentAccountId,
        allowDirectPosting: this.draft.allowDirectPosting,
      } satisfies CreateChartOfAccountPayload);

    request.pipe(finalize(() => this.saving.set(false))).subscribe({
      next: () => {
        this.successMessage.set(editingId ? 'Account updated.' : 'Account created.');
        this.resetEditor(form);
        this.load();
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected edit(account: ChartOfAccount): void {
    this.editingId.set(account.id);
    this.draft = {
      code: account.code,
      name: account.name,
      accountType: account.accountType,
      normalBalance: account.normalBalance,
      parentAccountId: account.parentAccountId ?? '',
      allowDirectPosting: account.allowDirectPosting,
      isActive: account.isActive,
    };
    this.errorMessage.set(null);
    this.successMessage.set(null);
  }

  protected changeAccountType(accountType: ChartAccountType): void {
    this.draft.accountType = accountType;
    this.draft.parentAccountId = '';
  }

  protected resetEditor(form: NgForm): void {
    this.editingId.set(null);
    this.draft = this.createEmptyDraft();
    form.resetForm(this.draft);
  }

  protected accountTypeLabel(accountType: ChartAccountType): string {
    return this.accountTypeOptions.find((option) => option.value === accountType)?.label ?? 'Unknown';
  }

  protected normalBalanceLabel(normalBalance: NormalBalance): string {
    return this.normalBalanceOptions.find((option) => option.value === normalBalance)?.label ?? 'Unknown';
  }

  private createEmptyDraft() {
    return {
      code: '',
      name: '',
      accountType: ChartAccountType.Asset,
      normalBalance: NormalBalance.Debit,
      parentAccountId: '',
      allowDirectPosting: false,
      isActive: true,
    };
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse && typeof error.error === 'string') {
      return error.error;
    }
    return 'The chart of accounts could not be loaded or saved.';
  }
}
