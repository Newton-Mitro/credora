import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, HostListener, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { AppIconComponent } from '../shared/app-icon.component';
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

interface ChartOfAccountsTreeRow {
  account: ChartOfAccount;
  depth: number;
  hasChildren: boolean;
  childCount: number;
  expanded: boolean;
}

interface ChartOfAccountsCategory {
  type: ChartAccountType;
  label: string;
}

@Component({
  selector: 'app-chart-of-accounts-page',
  imports: [FormsModule, AppIconComponent, CheckboxFieldComponent, SelectFieldComponent, TextFieldComponent],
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
  protected readonly editorOpen = signal(false);
  protected readonly updatingParentId = signal<string | null>(null);
  protected readonly canManage = signal(
    this.auth.hasActiveOrganizationPermission('accounting.chart-of-accounts.manage'),
  );
  protected readonly editingId = signal<string | null>(null);
  private readonly expandedAccountIds = signal<ReadonlySet<string>>(new Set());
  private readonly parentSelections = signal<ReadonlyMap<string, string>>(new Map());
  protected readonly draggedAccountId = signal<string | null>(null);
  protected readonly dropTargetId = signal<string | null>(null);
  private readonly collapsedCategoryTypes = signal<ReadonlySet<ChartAccountType>>(new Set());
  protected readonly accountCategories: readonly ChartOfAccountsCategory[] = [
    { type: ChartAccountType.Asset, label: 'Asset' },
    { type: ChartAccountType.Liability, label: 'Liability' },
    { type: ChartAccountType.Equity, label: 'Equity' },
    { type: ChartAccountType.Income, label: 'Income' },
    { type: ChartAccountType.Expense, label: 'Expense' },
  ];
  protected readonly treeRows = computed<ChartOfAccountsTreeRow[]>(() => {
    const accounts = [...this.accounts()].sort((left, right) =>
      left.code.localeCompare(right.code, undefined, { numeric: true, sensitivity: 'base' }),
    );
    const accountIds = new Set(accounts.map((account) => account.id));
    const childrenByParent = new Map<string | null, ChartOfAccount[]>();
    const parentByAccount = new Map<string, string | null>();

    for (const account of accounts) {
      const parentId = account.parentAccountId && accountIds.has(account.parentAccountId)
        ? account.parentAccountId
        : null;
      parentByAccount.set(account.id, parentId);
      const children = childrenByParent.get(parentId) ?? [];
      children.push(account);
      childrenByParent.set(parentId, children);
    }

    const expandedAccountIds = this.expandedAccountIds();
    const visited = new Set<string>();
    const rows: ChartOfAccountsTreeRow[] = [];
    const addAccount = (account: ChartOfAccount, depth: number): void => {
      if (visited.has(account.id)) return;
      visited.add(account.id);

      const children = childrenByParent.get(account.id) ?? [];
      const expanded = expandedAccountIds.has(account.id);
      rows.push({ account, depth, hasChildren: children.length > 0, childCount: children.length, expanded });
      if (expanded) {
        for (const child of children) addAccount(child, depth + 1);
      }
    };

    for (const account of childrenByParent.get(null) ?? []) addAccount(account, 0);
    for (const account of accounts) {
      if (visited.has(account.id)) continue;

      let parentId = parentByAccount.get(account.id) ?? null;
      const checkedAncestors = new Set<string>();
      let hasVisitedAncestor = false;
      while (parentId && !checkedAncestors.has(parentId)) {
        if (visited.has(parentId)) {
          hasVisitedAncestor = true;
          break;
        }
        checkedAncestors.add(parentId);
        parentId = parentByAccount.get(parentId) ?? null;
      }

      if (!hasVisitedAncestor) addAccount(account, 0);
    }

    return rows;
  });
  protected readonly accountGroups = computed(() => {
    const accounts = this.accounts();
    const rows = this.treeRows();
    const collapsedCategories = this.collapsedCategoryTypes();
    return this.accountCategories.map((category) => ({
      ...category,
      accountCount: accounts.filter((account) => account.accountType === category.type).length,
      rows: rows.filter((row) => row.account.accountType === category.type),
      expanded: !collapsedCategories.has(category.type),
    }));
  });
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
    return this.buildParentAccountOptions(this.draft.accountType, this.editingId());
  }

  protected parentAccountOptionsFor(account: ChartOfAccount): readonly SelectFieldOption[] {
    return this.buildParentAccountOptions(account.accountType, account.id);
  }

  protected parentSelectionFor(account: ChartOfAccount): string {
    return this.parentSelections().get(account.id) ?? account.parentAccountId ?? '';
  }

  private buildParentAccountOptions(
    accountType: ChartAccountType,
    currentAccountId: string | null,
  ): readonly SelectFieldOption[] {
    const excludedIds = currentAccountId ? this.descendantAccountIds(currentAccountId) : new Set<string>();
    const accountsById = new Map(this.accounts().map((account) => [account.id, account]));
    return [
      { value: '', label: 'No parent account' },
      ...this.accounts()
        .filter((account) =>
          account.isActive &&
          account.id !== currentAccountId &&
          !excludedIds.has(account.id) &&
          account.accountType === accountType,
        )
        .map((account) => ({
          value: account.id,
          label: this.accountHierarchyPath(account, accountsById),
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
      next: (accounts) => {
        this.accounts.set(accounts);
        this.parentSelections.set(new Map(
          accounts.map((account) => [account.id, account.parentAccountId ?? '']),
        ));
        this.expandedAccountIds.set(new Set(
          accounts.flatMap((account) => account.parentAccountId ? [account.parentAccountId] : []),
        ));
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected save(form: NgForm): void {
    if (form.invalid || this.saving() || this.updatingParentId()) {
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
        this.resetEditor();
        this.load();
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected openCreate(): void {
    this.editingId.set(null);
    this.draft = this.createEmptyDraft();
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.editorOpen.set(true);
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
    this.editorOpen.set(true);
    this.errorMessage.set(null);
    this.successMessage.set(null);
  }

  protected closeEditor(): void {
    if (this.saving()) return;
    this.resetEditor();
  }

  protected updateParent(account: ChartOfAccount, selectedParentId: string): void {
    const parentAccountId = selectedParentId || null;
    const previousParentId = this.parentSelectionFor(account);
    if (selectedParentId === previousParentId || this.updatingParentId()) return;

    this.parentSelections.update((selections) =>
      new Map(selections).set(account.id, selectedParentId),
    );
    this.updatingParentId.set(account.id);
    this.errorMessage.set(null);
    this.successMessage.set(null);
    this.api.update(account.id, {
      name: account.name,
      accountType: account.accountType,
      normalBalance: account.normalBalance,
      parentAccountId,
      allowDirectPosting: account.allowDirectPosting,
      isActive: account.isActive,
    } satisfies UpdateChartOfAccountPayload).pipe(finalize(() => this.updatingParentId.set(null))).subscribe({
      next: () => {
        this.successMessage.set('Parent account updated.');
        this.load();
      },
      error: (error: unknown) => {
        const message = this.describeError(error);
        this.parentSelections.update((selections) =>
          new Map(selections).set(account.id, previousParentId),
        );
        this.load();
        this.errorMessage.set(message);
      },
    });
  }

  protected startAccountDrag(account: ChartOfAccount, event: DragEvent): void {
    if (!this.canManage() || this.updatingParentId()) {
      event.preventDefault();
      return;
    }

    this.draggedAccountId.set(account.id);
    if (event.dataTransfer) {
      event.dataTransfer.effectAllowed = 'move';
      event.dataTransfer.setData('text/plain', account.id);
    }
  }

  protected allowAccountDrop(event: DragEvent, target: ChartOfAccount): void {
    const draggedAccount = this.draggedAccount();
    if (!draggedAccount ||
        !this.canDropOnAccount(draggedAccount, target) ||
        draggedAccount.parentAccountId === target.id) {
      return;
    }

    event.preventDefault();
    if (event.dataTransfer) event.dataTransfer.dropEffect = 'move';
    this.dropTargetId.set(`account:${target.id}`);
  }

  protected dropOnAccount(event: DragEvent, target: ChartOfAccount): void {
    event.preventDefault();
    const draggedAccount = this.draggedAccount();
    if (draggedAccount &&
        this.canDropOnAccount(draggedAccount, target) &&
        draggedAccount.parentAccountId !== target.id) {
      this.updateParent(draggedAccount, target.id);
    }
    this.endAccountDrag();
  }

  protected allowCategoryDrop(event: DragEvent, category: ChartAccountType): void {
    const draggedAccount = this.draggedAccount();
    if (!draggedAccount ||
        draggedAccount.accountType !== category ||
        !draggedAccount.parentAccountId ||
        this.updatingParentId()) {
      return;
    }

    event.preventDefault();
    if (event.dataTransfer) event.dataTransfer.dropEffect = 'move';
    this.dropTargetId.set(`category:${category}`);
  }

  protected dropOnCategory(event: DragEvent, category: ChartAccountType): void {
    event.preventDefault();
    const draggedAccount = this.draggedAccount();
    if (draggedAccount &&
        draggedAccount.accountType === category &&
        draggedAccount.parentAccountId &&
        !this.updatingParentId()) {
      this.updateParent(draggedAccount, '');
    }
    this.endAccountDrag();
  }

  protected clearDropTarget(targetId: string): void {
    if (this.dropTargetId() === targetId) this.dropTargetId.set(null);
  }

  protected endAccountDrag(): void {
    this.draggedAccountId.set(null);
    this.dropTargetId.set(null);
  }

  protected changeAccountType(accountType: ChartAccountType): void {
    this.draft.accountType = accountType;
    this.draft.parentAccountId = '';
  }

  protected toggleExpanded(accountId: string): void {
    const expanded = new Set(this.expandedAccountIds());
    if (expanded.has(accountId)) {
      expanded.delete(accountId);
    } else {
      expanded.add(accountId);
    }
    this.expandedAccountIds.set(expanded);
  }

  protected toggleCategory(category: ChartAccountType): void {
    const collapsed = new Set(this.collapsedCategoryTypes());
    if (collapsed.has(category)) {
      collapsed.delete(category);
    } else {
      collapsed.add(category);
    }
    this.collapsedCategoryTypes.set(collapsed);
  }

  protected expandAll(): void {
    this.collapsedCategoryTypes.set(new Set());
    this.expandedAccountIds.set(new Set(
      this.accounts().flatMap((account) => account.parentAccountId ? [account.parentAccountId] : []),
    ));
  }

  protected collapseAll(): void {
    this.collapsedCategoryTypes.set(new Set(this.accountCategories.map((category) => category.type)));
    this.expandedAccountIds.set(new Set());
  }

  private resetEditor(): void {
    this.editorOpen.set(false);
    this.editingId.set(null);
    this.draft = this.createEmptyDraft();
  }

  private descendantAccountIds(accountId: string): Set<string> {
    const childrenByParent = new Map<string, string[]>();
    for (const account of this.accounts()) {
      if (!account.parentAccountId) continue;
      const children = childrenByParent.get(account.parentAccountId) ?? [];
      children.push(account.id);
      childrenByParent.set(account.parentAccountId, children);
    }

    const descendants = new Set<string>();
    const pending = [accountId];
    while (pending.length > 0) {
      const currentId = pending.pop()!;
      for (const childId of childrenByParent.get(currentId) ?? []) {
        if (descendants.has(childId)) continue;
        descendants.add(childId);
        pending.push(childId);
      }
    }
    return descendants;
  }

  private draggedAccount(): ChartOfAccount | undefined {
    const draggedId = this.draggedAccountId();
    return draggedId ? this.accounts().find((account) => account.id === draggedId) : undefined;
  }

  private canDropOnAccount(draggedAccount: ChartOfAccount, target: ChartOfAccount): boolean {
    return this.canManage() &&
      !this.updatingParentId() &&
      draggedAccount.id !== target.id &&
      draggedAccount.accountType === target.accountType &&
      !this.descendantAccountIds(draggedAccount.id).has(target.id);
  }

  private accountHierarchyPath(
    account: ChartOfAccount,
    accountsById: ReadonlyMap<string, ChartOfAccount>,
  ): string {
    const path: string[] = [];
    const visited = new Set<string>();
    let current: ChartOfAccount | undefined = account;

    while (current && !visited.has(current.id)) {
      visited.add(current.id);
      path.unshift(`${current.code} — ${current.name}`);
      current = current.parentAccountId ? accountsById.get(current.parentAccountId) : undefined;
    }

    return path.join(' / ');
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

  @HostListener('document:keydown.escape', ['$event'])
  protected closeOnEscape(event: Event): void {
    if (this.editorOpen() && !this.saving() && !event.defaultPrevented) {
      this.closeEditor();
    }
  }
}
