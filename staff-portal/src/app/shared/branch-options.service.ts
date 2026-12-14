import { computed, inject, Injectable, signal } from '@angular/core';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { BranchesApiService } from '../branches/branches-api.service';
import { SelectFieldOption } from './forms/select-field.component';

@Injectable({ providedIn: 'root' })
export class BranchOptionsService {
  private readonly auth = inject(AuthService);
  private readonly api = inject(BranchesApiService);
  private readonly branches = signal<readonly { id: string; code: string; name: string }[]>([]);
  readonly loading = signal(false);
  readonly error = signal<string | null>(null);
  private loadGeneration = 0;
  readonly assignedBranchId = computed(() => this.auth.activeOrganizationBranchId());
  readonly canOverrideAssignedBranch = computed(() =>
    this.auth.hasActiveOrganizationPermission('branches.manage'),
  );
  readonly assignedBranchLabel = computed(() => {
    const branchId = this.assignedBranchId();
    if (!branchId) return 'No branch assigned';
    const branch = this.branches().find((item) => item.id === branchId);
    return branch ? `${branch.name} (${branch.code})` : 'Assigned branch';
  });
  readonly options = computed<readonly SelectFieldOption[]>(() =>
    this.branches().map((branch) => ({
      value: branch.id,
      label: `${branch.name} (${branch.code})`,
    })),
  );

  load(): void {
    const generation = ++this.loadGeneration;
    const organizationId = this.auth.activeOrganizationId();
    const canReadBranches =
      this.auth.hasActiveOrganizationPermission('branches.read') ||
      this.auth.hasActiveOrganizationPermission('branches.manage');
    if (!organizationId || !canReadBranches) {
      this.branches.set([]);
      this.loading.set(false);
      this.error.set(null);
      return;
    }

    this.branches.set([]);
    this.loading.set(true);
    this.error.set(null);
    this.api.list().pipe(finalize(() => {
      if (generation === this.loadGeneration) {
        this.loading.set(false);
      }
    })).subscribe({
      next: (branchList) => {
        if (generation === this.loadGeneration &&
            this.auth.activeOrganizationId() === organizationId) {
          this.branches.set(branchList.filter((branch) => branch.isActive));
        }
      },
      error: () => {
        if (generation === this.loadGeneration &&
            this.auth.activeOrganizationId() === organizationId) {
          this.branches.set([]);
          this.error.set('Branches could not be loaded.');
        }
      },
    });
  }
}
