import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { AppIconComponent } from '../shared/app-icon.component';
import { IdentifierDisplayComponent } from '../shared/identifier-display.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { PaginationComponent } from '../shared/pagination.component';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { AuditApiService, AuditEvent } from './audit-api.service';

@Component({
  selector: 'app-audit-page',
  imports: [DatePipe, FormsModule, AppIconComponent, IdentifierDisplayComponent, TextFieldComponent, PaginationComponent],
  templateUrl: './audit-page.component.html',
})
export class AuditPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(AuditApiService);
  protected readonly events = signal<AuditEvent[]>([]);
  protected readonly page = signal(1);
  protected readonly pageSize = DEFAULT_PAGE_SIZE;
  protected readonly totalCount = signal(0);
  protected readonly loading = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly resourceType = signal('');
  protected readonly actor = signal('');
  protected readonly canReadAudit = computed(() =>
    this.auth.hasActiveOrganizationPermission('audit.read'),
  );

  constructor() {
    effect(() => {
      const organizationId = this.auth.activeOrganizationId();
      if (!organizationId || !this.canReadAudit()) {
        this.events.set([]);
        this.totalCount.set(0);
        return;
      }
      this.load(1);
    });
  }

  protected load(page: number): void {
    this.page.set(page);
    this.loading.set(true);
    this.errorMessage.set(null);
    this.api.list(page, this.pageSize, this.resourceType(), this.actor()).pipe(
      finalize(() => this.loading.set(false)),
    ).subscribe({
      next: (result) => {
        this.events.set(result.items);
        this.totalCount.set(result.totalCount);
      },
      error: (error: unknown) => this.errorMessage.set(this.describeError(error)),
    });
  }

  protected applyFilters(): void {
    this.load(1);
  }

  protected clearFilters(): void {
    this.resourceType.set('');
    this.actor.set('');
    this.load(1);
  }

  protected methodClasses(method: string): string {
    if (method === 'POST') return 'border-success/30 bg-success/10 text-success';
    if (method === 'DELETE') return 'border-danger/30 bg-danger/10 text-danger';
    if (method === 'PUT' || method === 'PATCH') return 'border-primary/30 bg-accent text-primary';
    return 'border-border bg-background text-muted';
  }

  protected actionClasses(action: string): string {
    if (action === 'Create') return 'border-success/30 bg-success/10 text-success';
    if (action === 'Delete') return 'border-danger/30 bg-danger/10 text-danger';
    if (action === 'Update') return 'border-primary/30 bg-accent text-primary';
    return 'border-border bg-background text-muted';
  }

  protected initials(name: string): string {
    const parts = name.trim().split(/\s+/).filter(Boolean);
    return parts.slice(0, 2).map((part) => part[0]?.toUpperCase()).join('') || 'S';
  }

  protected fieldCount(event: AuditEvent): number {
    return event.changes.reduce((total, change) => total + change.fields.length, 0);
  }

  protected formatValue(value: string | null): string {
    return value ?? 'No value';
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 401 || error.status === 403) {
        return 'Your role does not allow access to the audit log.';
      }
      return `Audit events could not be loaded (HTTP ${error.status}).`;
    }
    return 'Audit events could not be loaded.';
  }
}
