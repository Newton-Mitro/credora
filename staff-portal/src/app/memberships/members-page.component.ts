import { HttpErrorResponse } from '@angular/common/http';
import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { PaginationComponent } from '../shared/pagination.component';
import { Member, MemberPortalAccountSummary, MembersApiService } from './members-api.service';

@Component({
  selector: 'app-members-page',
  imports: [DatePipe, PaginationComponent, RouterLink],
  templateUrl: './members-page.component.html',
})
export class MembersPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(MembersApiService);
  protected readonly members = signal<Member[]>([]);
  protected readonly page = signal(1);
  protected readonly pageSize = DEFAULT_PAGE_SIZE;
  protected readonly totalCount = signal(0);
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly portalAccounts = signal<MemberPortalAccountSummary[]>([]);
  protected readonly portalAccountsLoading = signal(false);
  protected readonly portalAccountsError = signal<string | null>(null);
  protected readonly portalAccountActionError = signal<string | null>(null);
  protected readonly portalAccountSuccess = signal<string | null>(null);
  protected readonly provisioningMemberId = signal<string | null>(null);
  protected readonly portalUserIds = signal<Record<string, string>>({});
  protected readonly canReadCertificate = computed(() =>
    this.auth.hasActiveOrganizationPermission('customers.read'),
  );
  protected readonly canManagePortalAccounts = computed(() =>
    this.auth.hasActiveOrganizationPermission('members.manage'),
  );

  protected readonly statuses = ['Pending approval', 'Active', 'Suspended', 'Resigned', 'Cancelled'];

  constructor() {
    this.load();
    if (this.canManagePortalAccounts()) this.loadPortalAccounts();
  }

  protected changePage(page: number): void {
    this.page.set(page);
    this.load();
  }

  protected portalAccountFor(memberId: string): MemberPortalAccountSummary | undefined {
    return this.portalAccounts().find((account) => account.memberId === memberId);
  }

  protected setPortalUserId(memberId: string, event: Event): void {
    const userId = (event.target as HTMLInputElement).value;
    this.portalUserIds.update((ids) => ({ ...ids, [memberId]: userId }));
  }

  protected provisionPortalAccount(member: Member): void {
    if (!this.canManagePortalAccounts() || member.status !== 1 || this.provisioningMemberId()) return;

    const userId = this.portalUserIds()[member.id]?.trim() ?? '';
    if (!/^[0-9a-f]{8}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{4}-[0-9a-f]{12}$/i.test(userId)) {
      this.portalAccountActionError.set('Enter a valid user ID.');
      return;
    }

    this.portalAccountActionError.set(null);
    this.portalAccountSuccess.set(null);
    this.provisioningMemberId.set(member.id);
    this.api.provisionPortalAccount(member.id, userId).pipe(
      finalize(() => this.provisioningMemberId.set(null)),
    ).subscribe({
      next: (account) => {
        this.portalAccounts.update((accounts) => [
          ...accounts.filter((item) => item.memberId !== account.memberId),
          account,
        ]);
        this.portalUserIds.update((ids) => ({ ...ids, [member.id]: '' }));
        this.portalAccountSuccess.set(`Portal account linked for ${member.memberNumber}.`);
      },
      error: (error: unknown) => this.portalAccountActionError.set(this.describePortalError(error)),
    });
  }

  protected loadPortalAccounts(): void {
    if (!this.canManagePortalAccounts()) return;
    this.portalAccountsLoading.set(true);
    this.portalAccountsError.set(null);
    this.api.portalAccounts().pipe(
      finalize(() => this.portalAccountsLoading.set(false)),
    ).subscribe({
      next: (accounts) => this.portalAccounts.set(accounts),
      error: (error: unknown) => this.portalAccountsError.set(this.describePortalError(error)),
    });
  }

  private load(): void {
    this.loading.set(true);
    this.api.listPage(this.page(), this.pageSize).pipe(finalize(() => this.loading.set(false))).subscribe({
      next: (result) => {
        this.members.set(result.items);
        this.totalCount.set(result.totalCount);
      },
      error: (error: unknown) => this.errorMessage.set(
        error instanceof HttpErrorResponse && typeof error.error === 'string'
          ? error.error
          : 'Member data could not be loaded.',
      ),
    });
  }

  private describePortalError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (typeof error.error === 'string' && error.error.trim()) return error.error;
      if (error.status === 403) return 'You do not have permission to manage member portal accounts.';
      if (error.status === 0) return 'The server could not be reached. Check the connection and try again.';
    }
    return 'The member portal account operation could not be completed.';
  }
}
