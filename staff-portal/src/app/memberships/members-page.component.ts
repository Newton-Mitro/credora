import { HttpErrorResponse } from '@angular/common/http';
import { DatePipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { PaginationComponent } from '../shared/pagination.component';
import { Member, MembersApiService } from './members-api.service';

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
  protected readonly canReadCertificate = computed(() =>
    this.auth.hasActiveOrganizationPermission('customers.read'),
  );

  protected readonly statuses = ['Pending approval', 'Active', 'Suspended', 'Resigned', 'Cancelled'];

  constructor() {
    this.load();
  }

  protected changePage(page: number): void {
    this.page.set(page);
    this.load();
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
}
