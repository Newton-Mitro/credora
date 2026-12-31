import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, inject, signal } from '@angular/core';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { AppIconComponent } from '../shared/app-icon.component';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import { IdentifierDisplayComponent } from '../shared/identifier-display.component';
import { compactIdentifier } from '../shared/identifier-utils';
import { PaginationComponent } from '../shared/pagination.component';
import { UserFeedbackService } from '../shared/user-feedback.service';
import {
  CustomerStatus,
  CustomerSummary,
  CustomersApiService,
  CustomerType,
} from '../customers/customers-api.service';
import {
  MembershipApplication,
  MembershipApplicationDecision,
  MembershipApplicationStatus,
  MembershipEligibilityDecision,
  MembershipApplicationsApiService,
} from './membership-applications-api.service';

@Component({
  selector: 'app-membership-applications-page',
  imports: [DatePipe, FormsModule, AppIconComponent, IdentifierDisplayComponent, RouterLink, PaginationComponent],
  templateUrl: './membership-applications-page.component.html',
})
export class MembershipApplicationsPageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(MembershipApplicationsApiService);
  private readonly customersApi = inject(CustomersApiService);
  private readonly feedback = inject(UserFeedbackService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private organizationGeneration = 0;
  protected readonly isIndexPage = this.route.snapshot.routeConfig?.path === 'index';
  protected readonly page = signal(1);
  protected readonly pageSize = DEFAULT_PAGE_SIZE;
  protected readonly totalCount = signal(0);
  protected readonly MembershipApplicationStatus = MembershipApplicationStatus;
  protected readonly MembershipApplicationDecision = MembershipApplicationDecision;
  protected readonly MembershipEligibilityDecision = MembershipEligibilityDecision;
  protected readonly hasActiveOrganization = computed(() => !!this.auth.activeOrganizationId());
  protected readonly canReadApplications = computed(() =>
    this.auth.hasActiveOrganizationPermission('membership.read'),
  );
  protected readonly canApply = computed(() =>
    this.auth.hasActiveOrganizationPermission('membership.apply'),
  );
  protected readonly canReviewApplications = computed(() =>
    this.auth.hasActiveOrganizationPermission('membership.review'),
  );
  protected readonly canFinalizeApplications = computed(() =>
    this.auth.hasActiveOrganizationPermission('membership.final-approve') &&
    this.auth.hasActiveOrganizationPermission('members.manage') &&
    this.canReadApplications() &&
    this.canReadCustomers(),
  );
  protected readonly canReadCustomers = computed(() =>
    this.auth.hasActiveOrganizationPermission('customers.read'),
  );
  protected readonly canStartApplication = computed(() =>
    this.canApply() && this.canReadApplications() && this.canReadCustomers(),
  );
  protected readonly canAccessPage = computed(() =>
    this.canReadApplications() || this.canApply() || this.canReviewApplications(),
  );
  protected readonly applications = signal<MembershipApplication[]>([]);
  protected readonly customers = signal<CustomerSummary[]>([]);
  protected readonly isLoadingApplications = signal(false);
  protected readonly isLoadingCustomers = signal(false);
  protected readonly isCreating = signal(false);
  protected readonly submittingApplicationId = signal<string | null>(null);
  protected readonly reviewingApplicationId = signal<string | null>(null);
  protected readonly finalizingApplicationId = signal<string | null>(null);
  protected readonly pageError = signal<string | null>(null);
  protected readonly customerError = signal<string | null>(null);
  protected readonly actionError = signal<string | null>(null);
  protected readonly successMessage = signal<string | null>(null);
  protected customerIdDraft = '';
  protected readonly availableCustomers = computed(() => {
    const applicationCustomerIds = new Set(this.applications().map((application) => application.customerId));
    return this.customers().filter((customer) =>
      customer.status === CustomerStatus.Verified &&
      !applicationCustomerIds.has(customer.id),
    );
  });

  constructor() {
    effect(() => {
      const organizationId = this.auth.activeOrganizationId();
      const canReadApplications = this.canReadApplications();
      const canReadCustomers = this.canReadCustomers();
      const generation = ++this.organizationGeneration;

      this.applications.set([]);
      this.page.set(1);
      this.totalCount.set(0);
      this.customers.set([]);
      this.customerIdDraft = '';
      this.pageError.set(null);
      this.customerError.set(null);
      this.actionError.set(null);
      this.successMessage.set(null);
      this.isLoadingApplications.set(false);
      this.isLoadingCustomers.set(false);
      this.isCreating.set(false);
      this.submittingApplicationId.set(null);
      this.reviewingApplicationId.set(null);
      this.finalizingApplicationId.set(null);

      if (!organizationId) return;
      if (canReadApplications) this.loadApplications(generation, this.isIndexPage, 1);
      if (canReadCustomers) this.loadCustomers(generation);
    });
  }

  protected changePage(page: number): void {
    if (page === this.page()) return;
    this.page.set(page);
    this.loadApplications(this.organizationGeneration, true, page);
  }

  protected createApplication(form: NgForm): void {
    if (form.invalid || !this.canStartApplication() || this.isCreating()) {
      form.control.markAllAsTouched();
      return;
    }

    const generation = this.organizationGeneration;
    this.actionError.set(null);
    this.successMessage.set(null);
    this.isCreating.set(true);

    this.api.create(this.customerIdDraft).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.isCreating.set(false);
      }),
    ).subscribe({
      next: (application) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((applications) => [application, ...applications]);
        this.customerIdDraft = '';
        form.resetForm({ customerId: '' });
        void this.router.navigateByUrl('/membership-applications/index');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) {
          this.actionError.set(this.describeRequestError(error));
        }
      },
    });
  }

  protected async submitApplication(application: MembershipApplication): Promise<void> {
    if (!this.canApply() || application.status !== MembershipApplicationStatus.Draft ||
        this.submittingApplicationId()) {
      return;
    }

    const generation = this.organizationGeneration;
    this.submittingApplicationId.set(application.id);
    this.actionError.set(null);
    this.successMessage.set(null);

    let confirmed: boolean;
    try {
      confirmed = await this.feedback.confirm(
        'Submit membership application?',
        `Submit ${compactIdentifier(application.applicationNumber)} for eligibility review?`,
        'Submit application',
      );
    } catch (error: unknown) {
      if (generation === this.organizationGeneration) {
        this.submittingApplicationId.set(null);
        this.actionError.set(this.describeRequestError(error));
      }
      return;
    }
    if (generation !== this.organizationGeneration) return;
    if (!confirmed) {
      this.submittingApplicationId.set(null);
      return;
    }

    this.api.submit(application.id).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.submittingApplicationId.set(null);
      }),
    ).subscribe({
      next: (submitted) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((applications) =>
          applications.map((item) => item.id === submitted.id ? submitted : item),
        );
        this.successMessage.set('Application submitted for review.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) {
          this.actionError.set(this.describeRequestError(error));
        }
      },
    });
  }

  protected async reviewApplication(
    application: MembershipApplication,
    decision: MembershipEligibilityDecision,
  ): Promise<void> {
    if (!this.canReviewApplications() ||
        ![MembershipApplicationStatus.Submitted, MembershipApplicationStatus.MoreInformationRequired]
          .includes(application.status) ||
        this.reviewingApplicationId()) {
      return;
    }

    const generation = this.organizationGeneration;
    this.reviewingApplicationId.set(application.id);
    this.actionError.set(null);
    this.successMessage.set(null);

    const title = decision === MembershipEligibilityDecision.Eligible
      ? 'Mark application eligible?'
      : decision === MembershipEligibilityDecision.MoreInformationRequired
        ? 'Request more information?'
        : 'Mark application not eligible?';
    const confirmButtonText = decision === MembershipEligibilityDecision.Eligible
      ? 'Mark eligible'
      : decision === MembershipEligibilityDecision.MoreInformationRequired
        ? 'Request information'
        : 'Mark not eligible';
    let notes: string | null;
    try {
      const result = await this.feedback.requestText(
        title,
        `Record this eligibility decision for ${compactIdentifier(application.applicationNumber)}.`,
        'Eligibility review notes (optional)',
        'Add notes for the applicant or next reviewer',
        confirmButtonText,
        false,
        1000,
      );
      if (generation !== this.organizationGeneration) return;
      if (result === null) {
        this.reviewingApplicationId.set(null);
        return;
      }
      notes = result || null;
    } catch (error: unknown) {
      if (generation === this.organizationGeneration) {
        this.reviewingApplicationId.set(null);
        this.actionError.set(this.describeRequestError(error));
      }
      return;
    }

    this.api.review(application.id, decision, notes).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) {
          this.reviewingApplicationId.set(null);
        }
      }),
    ).subscribe({
      next: (reviewed) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((applications) =>
          applications.map((item) => item.id === reviewed.id ? reviewed : item),
        );
        this.successMessage.set(decision === MembershipEligibilityDecision.Eligible
          ? 'Eligibility approved. Record the final membership decision when ready.'
          : decision === MembershipEligibilityDecision.MoreInformationRequired
            ? 'More information is required before eligibility can be confirmed.'
            : 'The application was rejected during eligibility review.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) {
          this.actionError.set(this.describeRequestError(error));
        }
      },
    });
  }

  protected async finalizeMembership(
    application: MembershipApplication,
    decision: MembershipApplicationDecision,
  ): Promise<void> {
    if (!this.canFinalizeApplications() ||
        application.status !== MembershipApplicationStatus.Eligible ||
        this.finalizingApplicationId()) {
      return;
    }

    const generation = this.organizationGeneration;
    this.finalizingApplicationId.set(application.id);
    this.actionError.set(null);
    this.successMessage.set(null);
    const isApproval = decision === MembershipApplicationDecision.Approved;
    let notes: string | null;
    try {
      const result = await this.feedback.requestText(
        isApproval ? 'Approve and activate membership?' : 'Reject membership application?',
        `Record the final membership decision for ${compactIdentifier(application.applicationNumber)}.`,
        'Final decision notes (optional)',
        'Add notes for the applicant or audit history',
        isApproval ? 'Approve & activate' : 'Final reject',
        false,
        1000,
      );
      if (generation !== this.organizationGeneration) return;
      if (result === null) {
        this.finalizingApplicationId.set(null);
        return;
      }
      notes = result || null;
    } catch (error: unknown) {
      if (generation === this.organizationGeneration) {
        this.finalizingApplicationId.set(null);
        this.actionError.set(this.describeRequestError(error));
      }
      return;
    }

    this.api.recordFinalDecision(application.id, decision, notes).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.finalizingApplicationId.set(null);
      }),
    ).subscribe({
      next: (reviewed) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.update((items) =>
          items.map((item) => item.id === reviewed.id ? reviewed : item),
        );
        this.successMessage.set(decision === MembershipApplicationDecision.Approved
          ? 'Membership approved and activated.'
          : 'Final membership decision recorded as rejected.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) this.actionError.set(this.describeRequestError(error));
      },
    });
  }

  protected customerName(customerId: string): string {
    const customer = this.customers().find((item) => item.id === customerId);
    if (!customer) return this.isLoadingCustomers() ? 'Loading customer…' : 'Customer unavailable';
    if (customer.customerType === CustomerType.Organization) {
      return customer.organizationName || 'Unnamed organization';
    }
    return [customer.firstName, customer.lastName].filter(Boolean).join(' ') || 'Unnamed customer';
  }

  protected statusLabel(status: MembershipApplicationStatus): string {
    switch (status) {
      case MembershipApplicationStatus.Submitted: return 'Submitted';
      case MembershipApplicationStatus.Eligible: return 'Eligible';
      case MembershipApplicationStatus.MoreInformationRequired: return 'More information required';
      case MembershipApplicationStatus.EligibilityRejected: return 'Eligibility rejected';
      case MembershipApplicationStatus.Approved: return 'Approved';
      case MembershipApplicationStatus.Rejected: return 'Rejected';
      default: return 'Draft';
    }
  }

  protected statusClasses(status: MembershipApplicationStatus): string {
    switch (status) {
      case MembershipApplicationStatus.Approved:
        return 'border-success/30 bg-success/10 text-success';
      case MembershipApplicationStatus.Rejected:
      case MembershipApplicationStatus.EligibilityRejected:
        return 'border-secondary/40 bg-secondary/15 text-foreground';
      case MembershipApplicationStatus.Eligible:
        return 'border-success/30 bg-success/10 text-success';
      case MembershipApplicationStatus.Submitted:
      case MembershipApplicationStatus.MoreInformationRequired:
        return 'border-primary/20 bg-accent text-primary';
      default:
        return 'border-border bg-background text-muted';
    }
  }

  private loadApplications(generation: number, paged: boolean, page: number): void {
    this.isLoadingApplications.set(true);
    const finalizeLoading = () => {
      if (generation === this.organizationGeneration) this.isLoadingApplications.set(false);
    };
    if (paged) {
      this.api.listPage(page, this.pageSize).pipe(finalize(finalizeLoading)).subscribe({
        next: (result) => {
          if (generation !== this.organizationGeneration) return;
          this.applications.set(result.items);
          this.totalCount.set(result.totalCount);
        },
        error: (error: unknown) => {
          if (generation === this.organizationGeneration) {
            this.pageError.set(this.describeRequestError(error));
          }
        },
      });
      return;
    }

    this.api.list().pipe(finalize(finalizeLoading)).subscribe({
      next: (applications) => {
        if (generation !== this.organizationGeneration) return;
        this.applications.set(applications);
        this.totalCount.set(applications.length);
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) {
          this.pageError.set(this.describeRequestError(error));
        }
      },
    });
  }

  private loadCustomers(generation: number): void {
    this.isLoadingCustomers.set(true);
    this.customersApi.list().pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.isLoadingCustomers.set(false);
      }),
    ).subscribe({
      next: (customers) => {
        if (generation === this.organizationGeneration) this.customers.set(customers);
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) {
          this.customerError.set(this.describeRequestError(error));
        }
      },
    });
  }

  private describeRequestError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 0) return 'The service could not be reached. Check the connection and try again.';
      if (error.status === 401 || error.status === 403) {
        return 'Your session or role does not allow this action. Refresh your session or contact an administrator.';
      }
      if (error.status === 409) {
        const apiMessage = typeof error.error === 'string'
          ? error.error.trim()
          : error.error?.message;
        return apiMessage ||
          'The application may have changed or no longer meet eligibility requirements. Reload the queue and try again.';
      }
      return `The request failed (HTTP ${error.status}). Check the details and try again.`;
    }
    return 'The request could not be completed. Try again.';
  }
}
