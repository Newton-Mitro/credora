import { DatePipe } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, computed, effect, HostListener, inject, OnDestroy, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { DomSanitizer, SafeResourceUrl } from '@angular/platform-browser';
import { finalize, map } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { AppIconComponent } from '../shared/app-icon.component';
import { BranchOptionsService } from '../shared/branch-options.service';
import { IdentifierDisplayComponent } from '../shared/identifier-display.component';
import { FileFieldComponent } from '../shared/forms/file-field.component';
import { SelectFieldComponent, SelectFieldOption } from '../shared/forms/select-field.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { TextareaFieldComponent } from '../shared/forms/textarea-field.component';
import { DEFAULT_PAGE_SIZE } from '../shared/pagination';
import {
  CreateCustomerPayload,
  CreateCustomerAddressPayload,
  CreateKycReviewPayload,
  CreateCustomerRelatedPartyPayload,
  UpdateCustomerPayload,
  CustomerIdentity,
  CustomerAddress,
  CustomerAddressType,
  CustomerActivity,
  CustomerActivityType,
  CustomerKycDecision,
  CustomerKycReview,
  CustomerDocument,
  CustomerRelatedParty,
  CustomerRelatedPartyType,
  CustomerStatus,
  CustomerSummary,
  CustomerType,
  CustomersApiService,
} from './customers-api.service';

interface CustomerDraft {
  branchId: string | null;
  customerType: CustomerType;
  organizationName: string;
  firstName: string;
  lastName: string;
  dateOfBirth: string;
  nationalId: string;
  passportNumber: string;
  address: string;
  email: string;
  phone: string;
}

interface CustomerEditDraft {
  branchId: string | null;
  customerType: CustomerType;
  organizationName: string;
  firstName: string;
  lastName: string;
  dateOfBirth: string;
  nationalId: string;
  passportNumber: string;
  address: string;
  email: string;
  phone: string;
}

interface ReviewDraft {
  decision: CustomerKycDecision;
  evidenceSummary: string;
  notes: string;
}

interface AddressDraft {
  addressType: CustomerAddressType;
  line1: string;
  line2: string;
  city: string;
  district: string;
  region: string;
  postalCode: string;
  countryCode: string;
}

interface RelatedPartyDraft {
  partyType: CustomerRelatedPartyType | null;
  name: string;
  relationship: string;
  email: string;
  phone: string;
}

@Component({
  selector: 'app-customers-page',
  imports: [
    DatePipe,
    FormsModule,
    AppIconComponent,
    IdentifierDisplayComponent,
    FileFieldComponent,
    RouterLink,
    SelectFieldComponent,
    TextFieldComponent,
    TextareaFieldComponent,
  ],
  templateUrl: './customers-page.component.html',
})
export class CustomersPageComponent implements OnDestroy {
  private readonly sanitizer = inject(DomSanitizer);
  protected readonly branchOptions = inject(BranchOptionsService);
  @HostListener('document:keydown.escape')
  protected closeCustomerModalsOnEscape(): void {
    if (this.isUpdatingCustomer() || this.isAddingAddress() || this.isUpdatingAddress() ||
        this.isAddingRelatedParty() || this.isUpdatingRelatedParty()) {
      return;
    }
    this.showCustomerEditForm.set(false);
    this.showAddressForm.set(false);
    this.editingAddressId.set(null);
    this.showRelatedPartyForm.set(false);
    this.editingRelatedPartyId.set(null);
  }
  private readonly auth = inject(AuthService);
  private readonly api = inject(CustomersApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  protected readonly customerId = toSignal(
    this.route.paramMap.pipe(map((params) => params.get('id'))),
    { initialValue: this.route.snapshot.paramMap.get('id') },
  );
  private organizationGeneration = 0;
  private customerListGeneration = 0;
  private reviewGeneration = 0;
  private addressGeneration = 0;
  private relatedPartyGeneration = 0;
  private documentGeneration = 0;
  private customerActivityGeneration = 0;
  private customerCreateGeneration = 0;
  private reviewSubmitGeneration = 0;
  private addressSubmitGeneration = 0;
  private relatedPartySubmitGeneration = 0;
  private documentUploadGeneration = 0;
  private documentDownloadGeneration = 0;
  private previewGeneration = 0;
  private profilePhotoObjectUrl: string | null = null;
  private previewObjectUrl: string | null = null;

  protected readonly CustomerType = CustomerType;
  protected readonly CustomerAddressType = CustomerAddressType;
  protected readonly CustomerStatus = CustomerStatus;
  protected readonly CustomerKycDecision = CustomerKycDecision;
  protected readonly hasActiveOrganization = computed(() => !!this.auth.activeOrganizationId());
  protected readonly activeOrganizationName = computed(() => {
    const organizationId = this.auth.activeOrganizationId();
    return this.auth.currentUser()?.organizations.find((organization) => organization.id === organizationId)?.name
      ?? 'Organization';
  });
  protected readonly canReadCustomers = computed(() =>
    this.auth.hasActiveOrganizationPermission('customers.read'),
  );
  protected readonly canCreateCustomers = computed(() =>
    this.auth.hasActiveOrganizationPermission('customers.create'),
  );
  protected readonly canReviewKyc = computed(() =>
    this.auth.hasActiveOrganizationPermission('customers.verify'),
  );
  protected readonly customers = signal<CustomerSummary[]>([]);
  protected readonly page = signal(1);
  protected readonly pageSize = DEFAULT_PAGE_SIZE;
  protected readonly totalCount = signal(0);
  protected readonly reviews = signal<CustomerKycReview[]>([]);
  protected readonly addresses = signal<CustomerAddress[]>([]);
  protected readonly relatedParties = signal<CustomerRelatedParty[]>([]);
  protected readonly documents = signal<CustomerDocument[]>([]);
  protected readonly customerActivities = signal<CustomerActivity[]>([]);
  protected readonly identity = signal<CustomerIdentity | null>(null);
  protected readonly isLoadingIdentity = signal(false);
  protected readonly selectedCustomerId = signal<string | null>(null);
  protected readonly selectedCustomer = computed(
    () => this.customers().find((customer) => customer.id === this.selectedCustomerId()) ?? null,
  );
  protected readonly customerCounts = computed(() => {
    const customers = this.customers();
    return {
      total: this.totalCount(),
      pending: customers.filter((customer) => customer.status === CustomerStatus.PendingKyc).length,
      verified: customers.filter((customer) => customer.status === CustomerStatus.Verified).length,
    };
  });
  protected readonly searchTerm = signal('');
  protected readonly appliedSearchTerm = signal('');
  protected readonly isLoadingCustomers = signal(false);
  protected readonly isLoadingProfile = signal(false);
  protected readonly isLoadingReviews = signal(false);
  protected readonly isLoadingAddresses = signal(false);
  protected readonly isLoadingRelatedParties = signal(false);
  protected readonly isLoadingDocuments = signal(false);
  protected readonly isLoadingCustomerActivity = signal(false);
  protected readonly isCreatingCustomer = signal(false);
  protected readonly isSubmittingReview = signal(false);
  protected readonly isAddingAddress = signal(false);
  protected readonly isAddingRelatedParty = signal(false);
  protected readonly isUploadingDocument = signal(false);
  protected readonly showCustomerEditForm = signal(false);
  protected readonly activeProfileSection = signal<
    'overview' | 'addresses' | 'related' | 'documents' | 'kyc' | 'activity'
  >('overview');
  protected readonly isUpdatingCustomer = signal(false);
  protected readonly editingAddressId = signal<string | null>(null);
  protected readonly editingRelatedPartyId = signal<string | null>(null);
  protected readonly isUpdatingAddress = signal(false);
  protected readonly isUpdatingRelatedParty = signal(false);
  protected readonly selectedDocumentFile = signal<File | null>(null);
  protected readonly documentTitle = signal('');
  protected readonly previewDocumentId = signal<string | null>(null);
  protected readonly previewDocumentUrl = signal<SafeResourceUrl | null>(null);
  protected readonly profilePhotoFile = signal<File | null>(null);
  protected readonly profilePhotoUrl = signal<string | null>(null);
  protected readonly showAddressForm = signal(false);
  protected readonly showRelatedPartyForm = signal(false);
  protected readonly pageError = signal<string | null>(null);
  protected readonly reviewError = signal<string | null>(null);
  protected readonly createError = signal<string | null>(null);
  protected readonly reviewSuccess = signal<string | null>(null);
  protected readonly addressError = signal<string | null>(null);
  protected readonly addressSuccess = signal<string | null>(null);
  protected readonly relatedPartyError = signal<string | null>(null);
  protected readonly relatedPartySuccess = signal<string | null>(null);
  protected readonly documentError = signal<string | null>(null);
  protected readonly documentLoadError = signal<string | null>(null);
  protected readonly documentSuccess = signal<string | null>(null);
  protected readonly customerActivityError = signal<string | null>(null);
  protected readonly customerTypeOptions: readonly SelectFieldOption[] = [
    { label: 'Individual', value: CustomerType.Individual },
    { label: 'Organization', value: CustomerType.Organization },
  ];
  protected readonly branchSelectOptions = computed(() =>
    [{
      value: '',
      label: this.branchOptions.assignedBranchId() ? 'Use assigned branch' : 'No branch selected',
    }, ...this.branchOptions.options()],
  );
  protected readonly addressTypes = [
    { value: CustomerAddressType.Present, label: 'Present' },
    { value: CustomerAddressType.Permanent, label: 'Permanent' },
    { value: CustomerAddressType.RegisteredOffice, label: 'Registered office' },
    { value: CustomerAddressType.Other, label: 'Other' },
  ];
  protected readonly relatedPartyTypes = [
    { value: CustomerRelatedPartyType.FamilyMember, label: 'Family member' },
    { value: CustomerRelatedPartyType.Nominee, label: 'Nominee' },
    { value: CustomerRelatedPartyType.Introducer, label: 'Introducer' },
  ];
  protected readonly reviewDecisionOptions = [
    { value: CustomerKycDecision.Approved, label: 'Approve verification' },
    { value: CustomerKycDecision.Rejected, label: 'Reject verification' },
    { value: CustomerKycDecision.MoreInformationRequired, label: 'Request more information' },
  ];
  protected readonly availableAddressTypes = computed(() => {
    const savedTypes = new Set(this.addresses().map((address) => address.addressType));
    return this.addressTypes.filter((addressType) => !savedTypes.has(addressType.value));
  });
  protected customerDraft = this.createEmptyCustomerDraft();
  protected customerEditDraft = this.createEmptyCustomerEditDraft();
  protected reviewDraft = this.createEmptyReviewDraft();
  protected addressDraft = this.createEmptyAddressDraft();
  protected relatedPartyDraft = this.createEmptyRelatedPartyDraft();

  constructor() {
    effect(() => {
      const organizationId = this.auth.activeOrganizationId();
      const canRead = this.canReadCustomers();
      const customerId = this.customerId();
      const generation = ++this.organizationGeneration;
      this.branchOptions.load();
      this.customerDraft = this.createEmptyCustomerDraft();
      this.customerEditDraft = this.createEmptyCustomerEditDraft();
      this.reviewGeneration++;
      this.addressGeneration++;
      this.relatedPartyGeneration++;
      this.documentGeneration++;
      this.customerActivityGeneration++;
      this.customerCreateGeneration++;
      this.reviewSubmitGeneration++;
      this.addressSubmitGeneration++;
      this.relatedPartySubmitGeneration++;
      this.documentUploadGeneration++;
      this.documentDownloadGeneration++;
      this.customers.set([]);
      this.page.set(1);
      this.totalCount.set(0);
      this.reviews.set([]);
      this.addresses.set([]);
      this.relatedParties.set([]);
      this.documents.set([]);
      this.customerActivities.set([]);
      this.identity.set(null);
      this.selectedDocumentFile.set(null);
      this.profilePhotoFile.set(null);
      this.clearProfilePhoto();
      this.selectedCustomerId.set(null);
      this.pageError.set(null);
      this.reviewError.set(null);
      this.reviewSuccess.set(null);
      this.addressError.set(null);
      this.addressSuccess.set(null);
      this.relatedPartyError.set(null);
      this.relatedPartySuccess.set(null);
      this.documentError.set(null);
      this.documentLoadError.set(null);
      this.documentSuccess.set(null);
      this.customerActivityError.set(null);
      this.createError.set(null);
      this.closeDocumentPreview();
      this.searchTerm.set('');
      this.appliedSearchTerm.set('');
      this.isLoadingCustomers.set(false);
      this.isLoadingProfile.set(false);
      this.isLoadingReviews.set(false);
      this.isLoadingAddresses.set(false);
      this.isLoadingRelatedParties.set(false);
      this.isLoadingDocuments.set(false);
      this.isLoadingCustomerActivity.set(false);
      this.isCreatingCustomer.set(false);
      this.isSubmittingReview.set(false);
      this.isAddingAddress.set(false);
      this.isAddingRelatedParty.set(false);
      this.isUploadingDocument.set(false);
      this.showAddressForm.set(false);
      this.showRelatedPartyForm.set(false);
      this.showCustomerEditForm.set(false);
      this.editingAddressId.set(null);
      this.editingRelatedPartyId.set(null);
      this.activeProfileSection.set('overview');

      if (!organizationId || !canRead) {
        this.isLoadingCustomers.set(false);
        return;
      }

      if (customerId) {
        this.loadCustomerProfile(generation, customerId);
      } else if (this.route.snapshot.routeConfig?.path === 'index') {
        this.loadCustomers(generation);
      }
    });
  }

  ngOnDestroy(): void {
    this.clearProfilePhoto();
    this.closeDocumentPreview();
  }

  protected applySearch(): void {
    this.appliedSearchTerm.set(this.searchTerm().trim());
    this.page.set(1);
    this.selectedCustomerId.set(null);
    this.loadCustomers(this.organizationGeneration);
  }

  protected changePage(page: number): void {
    if (page === this.page()) return;
    this.page.set(page);
    this.selectedCustomerId.set(null);
    this.loadCustomers(this.organizationGeneration);
  }

  protected createCustomer(form: NgForm): void {
    if (form.invalid || this.isCreatingCustomer()) {
      form.control.markAllAsTouched();
      return;
    }
    if (this.customerDraft.customerType === CustomerType.Individual &&
        (!this.customerDraft.firstName.trim() || !this.customerDraft.lastName.trim())) {
      this.createError.set('First and last name are required for an individual customer.');
      return;
    }
    if (this.customerDraft.customerType === CustomerType.Organization &&
        !this.customerDraft.organizationName.trim()) {
      this.createError.set('Organization name is required.');
      return;
    }

    const payload: CreateCustomerPayload = {
      branchId: this.customerDraft.branchId,
      customerType: this.customerDraft.customerType,
      organizationName: this.optionalValue(this.customerDraft.organizationName),
      firstName: this.optionalValue(this.customerDraft.firstName),
      lastName: this.optionalValue(this.customerDraft.lastName),
      dateOfBirth: this.customerDraft.customerType === CustomerType.Individual
        ? this.optionalValue(this.customerDraft.dateOfBirth)
        : null,
      nationalId: this.optionalValue(this.customerDraft.nationalId),
      passportNumber: this.optionalValue(this.customerDraft.passportNumber),
      phone: this.optionalValue(this.customerDraft.phone),
      email: this.optionalValue(this.customerDraft.email),
      address: this.optionalValue(this.customerDraft.address),
    };
    const generation = this.organizationGeneration;
    const createGeneration = ++this.customerCreateGeneration;
    this.createError.set(null);
    this.isCreatingCustomer.set(true);

    this.api.create(payload).pipe(
      finalize(() => {
        if (createGeneration === this.customerCreateGeneration) {
          this.isCreatingCustomer.set(false);
        }
      }),
    ).subscribe({
      next: (customer) => {
        if (generation !== this.organizationGeneration) return;
        this.customers.update((customers) => [customer, ...customers]);
        this.customerDraft = this.createEmptyCustomerDraft();
        form.resetForm(this.customerDraft);
        void this.router.navigateByUrl('/customers/index');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) {
          this.createError.set(this.describeRequestError(error));
        }
      },
    });
  }

  protected selectCustomer(customerId: string): void {
    this.selectedCustomerId.set(customerId);
    this.addressGeneration++;
    this.addressSubmitGeneration++;
    this.relatedPartyGeneration++;
    this.relatedPartySubmitGeneration++;
    this.documentGeneration++;
    this.customerActivityGeneration++;
    this.documentUploadGeneration++;
    this.documentDownloadGeneration++;
    this.closeDocumentPreview();
    this.reviews.set([]);
    this.addresses.set([]);
    this.relatedParties.set([]);
    this.documents.set([]);
    this.customerActivities.set([]);
    this.selectedDocumentFile.set(null);
    this.profilePhotoFile.set(null);
    this.clearProfilePhoto();
    this.reviewError.set(null);
    this.reviewSuccess.set(null);
    this.addressError.set(null);
    this.addressSuccess.set(null);
    this.relatedPartyError.set(null);
    this.relatedPartySuccess.set(null);
    this.documentError.set(null);
    this.documentLoadError.set(null);
    this.documentSuccess.set(null);
    this.customerActivityError.set(null);
    this.showAddressForm.set(false);
    this.showRelatedPartyForm.set(false);
    this.isLoadingAddresses.set(false);
    this.isLoadingRelatedParties.set(false);
    this.isLoadingDocuments.set(false);
    this.isLoadingCustomerActivity.set(false);
    this.isAddingAddress.set(false);
    this.isAddingRelatedParty.set(false);
    this.isUploadingDocument.set(false);
    this.loadReviews(customerId);
    this.loadAddresses(customerId);
    this.loadRelatedParties(customerId);
    this.loadDocuments(customerId);
    this.loadCustomerActivity(customerId);
    this.loadIdentity(customerId);
  }

  protected selectProfilePhoto(file: File | null): void {
    if (file && !/\.(jpe?g|png)$/i.test(file.name)) {
      this.profilePhotoFile.set(null);
      this.pageError.set('Choose a JPEG or PNG image for the customer photo.');
      return;
    }
    if (file && file.size > 3 * 1024 * 1024) {
      this.profilePhotoFile.set(null);
      this.pageError.set('The customer photo may not exceed 3 MiB.');
      return;
    }
    this.profilePhotoFile.set(file);
  }

  private clearProfilePhoto(): void {
    if (this.profilePhotoObjectUrl) {
      URL.revokeObjectURL(this.profilePhotoObjectUrl);
      this.profilePhotoObjectUrl = null;
    }
    this.profilePhotoUrl.set(null);
  }

  private loadIdentity(customerId: string): void {
    const generation = this.organizationGeneration;
    this.isLoadingIdentity.set(true);
    this.api.getIdentity(customerId).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration &&
            this.selectedCustomerId() === customerId) {
          this.isLoadingIdentity.set(false);
        }
      }),
    ).subscribe({
      next: (identity) => {
        if (generation === this.organizationGeneration &&
            this.selectedCustomerId() === customerId) {
          this.identity.set(identity);
        }
      },
      error: () => this.identity.set(null),
    });
  }

  private loadProfilePhoto(customerId: string, documentId: string): void {
    const generation = this.organizationGeneration;
    const documentGeneration = this.documentGeneration;
    this.api.downloadDocument(customerId, documentId).subscribe({
      next: (blob) => {
        if (generation !== this.organizationGeneration ||
            documentGeneration !== this.documentGeneration ||
            this.selectedCustomerId() !== customerId) return;
        if (this.profilePhotoObjectUrl) URL.revokeObjectURL(this.profilePhotoObjectUrl);
        this.profilePhotoObjectUrl = URL.createObjectURL(blob);
        this.profilePhotoUrl.set(this.profilePhotoObjectUrl);
      },
      error: () => {
        if (generation === this.organizationGeneration &&
            documentGeneration === this.documentGeneration &&
            this.selectedCustomerId() === customerId) {
          this.clearProfilePhoto();
        }
      },
    });
  }

  protected selectDocumentFile(file: File | null): void {
    this.selectedDocumentFile.set(file);
    if (file && !this.documentTitle().trim()) {
      this.documentTitle.set(file.name.replace(/\.[^.]+$/, '').replace(/[_-]+/g, ' '));
    }
    this.documentError.set(null);
    this.documentSuccess.set(null);

    if (file && file.size > 3 * 1024 * 1024) {
      this.documentError.set('Documents may not exceed 3 MiB.');
    } else if (file && !/\.(pdf|jpe?g|png)$/i.test(file.name)) {
      this.documentError.set('Choose a PDF, JPEG, or PNG file.');
    }
  }

  protected uploadDocument(): void {
    const customer = this.selectedCustomer();
    const file = this.selectedDocumentFile();
    const title = this.documentTitle().trim();
    if (!customer || !this.canCreateCustomers() || !file || title.length < 2 ||
        file.size > 3 * 1024 * 1024 || !/\.(pdf|jpe?g|png)$/i.test(file.name) ||
        this.isUploadingDocument()) {
      if (!title) this.documentError.set('Enter a document title.');
      return;
    }

    const generation = this.organizationGeneration;
    const customerId = customer.id;
    const uploadGeneration = ++this.documentUploadGeneration;
    this.documentError.set(null);
    this.documentSuccess.set(null);
    this.isUploadingDocument.set(true);

    this.api.uploadDocument(customerId, file, title).pipe(
      finalize(() => {
        if (uploadGeneration === this.documentUploadGeneration) {
          this.isUploadingDocument.set(false);
        }
      }),
    ).subscribe({
      next: (document) => {
        if (generation !== this.organizationGeneration ||
            this.selectedCustomerId() !== customerId) return;
        this.documents.update((documents) =>
          [document, ...documents].sort((left, right) =>
            right.createdAt.localeCompare(left.createdAt)),
        );
        this.selectedDocumentFile.set(null);
        this.documentTitle.set('');
        this.documentSuccess.set('Document uploaded and scanned successfully.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration &&
            this.selectedCustomerId() === customerId) {
          this.documentError.set(this.describeRequestError(error));
        }
      },
    });
  }

  protected previewDocument(document: CustomerDocument): void {
    const customer = this.selectedCustomer();
    if (!customer) return;
    const generation = this.organizationGeneration;
    const customerId = customer.id;
    const documentGeneration = this.documentGeneration;
    const previewGeneration = ++this.previewGeneration;
    this.documentError.set(null);
    this.api.downloadDocument(customerId, document.id).subscribe({
      next: (content) => {
        if (generation !== this.organizationGeneration ||
            documentGeneration !== this.documentGeneration ||
            previewGeneration !== this.previewGeneration ||
            this.selectedCustomerId() !== customerId) return;
        if (this.previewObjectUrl) URL.revokeObjectURL(this.previewObjectUrl);
        this.previewObjectUrl = URL.createObjectURL(
          new Blob([content], { type: document.contentType || 'application/pdf' }),
        );
        this.previewDocumentId.set(document.id);
        this.previewDocumentUrl.set(this.sanitizer.bypassSecurityTrustResourceUrl(this.previewObjectUrl));
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration &&
            documentGeneration === this.documentGeneration &&
            previewGeneration === this.previewGeneration &&
            this.selectedCustomerId() === customerId) {
          this.documentError.set(this.describeRequestError(error));
        }
      },
    });
  }

  protected closeDocumentPreview(): void {
    this.previewGeneration++;
    if (this.previewObjectUrl) {
      URL.revokeObjectURL(this.previewObjectUrl);
      this.previewObjectUrl = null;
    }
    this.previewDocumentId.set(null);
    this.previewDocumentUrl.set(null);
  }

  protected downloadDocument(document: CustomerDocument): void {
    const customer = this.selectedCustomer();
    if (!customer) return;

    const generation = this.organizationGeneration;
    const customerId = customer.id;
    const downloadGeneration = this.documentDownloadGeneration;
    this.documentError.set(null);
    this.api.downloadDocument(customerId, document.id).subscribe({
      next: (content) => {
        if (generation !== this.organizationGeneration ||
            downloadGeneration !== this.documentDownloadGeneration ||
            this.selectedCustomerId() !== customerId) return;
        const url = URL.createObjectURL(content);
        const link = window.document.createElement('a');
        link.href = url;
        link.download = document.fileName;
        window.document.body.append(link);
        link.click();
        link.remove();
        window.setTimeout(() => URL.revokeObjectURL(url), 0);
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration &&
            downloadGeneration === this.documentDownloadGeneration &&
            this.selectedCustomerId() === customerId) {
          this.documentError.set(this.describeRequestError(error));
        }
      },
    });
  }

  protected toggleCustomerEditForm(): void {
    const customer = this.selectedCustomer();
    if (!customer) return;
    if (!this.showCustomerEditForm()) {
      const generation = this.organizationGeneration;
      const customerId = customer.id;
      this.api.getIdentity(customer.id).subscribe({
        next: (identity) => {
          if (generation !== this.organizationGeneration ||
              this.selectedCustomerId() !== customerId) return;
          this.customerEditDraft = {
            branchId: identity.branchId ?? this.branchOptions.assignedBranchId(),
            customerType: identity.customerType,
            organizationName: identity.organizationName ?? '',
            firstName: identity.firstName ?? '',
            lastName: identity.lastName ?? '',
            dateOfBirth: identity.dateOfBirth ?? '',
            nationalId: identity.nationalId ?? '',
            passportNumber: identity.passportNumber ?? '',
            address: identity.address ?? '',
            email: identity.email ?? '',
            phone: identity.phone ?? '',
          };
          this.showCustomerEditForm.set(true);
        },
        error: (error: unknown) => {
          if (generation === this.organizationGeneration &&
              this.selectedCustomerId() === customerId) {
            this.pageError.set(this.describeRequestError(error));
          }
        },
      });
      return;
    }
    this.showCustomerEditForm.update((open) => !open);
  }

  protected updateCustomer(form: NgForm): void {
    const customer = this.selectedCustomer();
    if (!customer || !this.canCreateCustomers() || form.invalid || this.isUpdatingCustomer()) {
      form.control.markAllAsTouched();
      return;
    }

    const payload: UpdateCustomerPayload = {
      branchId: this.customerEditDraft.branchId,
      customerType: this.customerEditDraft.customerType,
      organizationName: this.customerEditDraft.customerType === CustomerType.Organization
        ? this.optionalValue(this.customerEditDraft.organizationName)
        : null,
      firstName: this.customerEditDraft.customerType === CustomerType.Individual
        ? this.optionalValue(this.customerEditDraft.firstName)
        : null,
      lastName: this.customerEditDraft.customerType === CustomerType.Individual
        ? this.optionalValue(this.customerEditDraft.lastName)
        : null,
      dateOfBirth: this.customerEditDraft.customerType === CustomerType.Individual
        ? this.optionalValue(this.customerEditDraft.dateOfBirth)
        : null,
      nationalId: this.optionalValue(this.customerEditDraft.nationalId),
      passportNumber: this.optionalValue(this.customerEditDraft.passportNumber),
      phone: this.optionalValue(this.customerEditDraft.phone),
      email: this.optionalValue(this.customerEditDraft.email),
      address: this.optionalValue(this.customerEditDraft.address),
    };

    const generation = this.organizationGeneration;
    const customerId = customer.id;
    this.isUpdatingCustomer.set(true);
    this.pageError.set(null);
    const saveProfile = (): void => {
      this.api.update(customerId, payload).pipe(
        finalize(() => {
          if (generation === this.organizationGeneration &&
              this.selectedCustomerId() === customerId) {
            this.isUpdatingCustomer.set(false);
          }
        }),
      ).subscribe({
        next: (updated) => {
          if (generation !== this.organizationGeneration ||
              this.selectedCustomerId() !== customerId) return;
          this.customers.update((customers) =>
            customers.map((item) => item.id === updated.id ? updated : item),
          );
          this.profilePhotoFile.set(null);
          this.showCustomerEditForm.set(false);
          this.loadDocuments(customerId);
        },
        error: (error: unknown) => {
          if (generation === this.organizationGeneration &&
              this.selectedCustomerId() === customerId) {
            this.pageError.set(this.describeRequestError(error));
          }
        },
      });
    };

    const photo = this.profilePhotoFile();
    if (photo) {
      this.api.uploadDocument(customerId, photo).subscribe({
        next: () => {
          if (generation === this.organizationGeneration &&
              this.selectedCustomerId() === customerId) {
            saveProfile();
          }
        },
        error: (error: unknown) => {
          if (generation !== this.organizationGeneration ||
              this.selectedCustomerId() !== customerId) return;
          this.isUpdatingCustomer.set(false);
          this.pageError.set(this.describeRequestError(error));
        },
      });
    } else {
      saveProfile();
    }
  }

  protected startAddressEdit(address: CustomerAddress): void {
    this.editingAddressId.set(address.id);
    this.addressDraft = {
      addressType: address.addressType,
      line1: address.line1,
      line2: address.line2 ?? '',
      city: address.city,
      district: address.district ?? '',
      region: address.region ?? '',
      postalCode: address.postalCode ?? '',
      countryCode: address.countryCode,
    };
  }

  protected cancelAddressEdit(): void {
    this.editingAddressId.set(null);
  }

  protected updateAddress(form: NgForm): void {
    const customer = this.selectedCustomer();
    const addressId = this.editingAddressId();
    if (!customer || !addressId || !this.canCreateCustomers() || form.invalid || this.isUpdatingAddress()) {
      form.control.markAllAsTouched();
      return;
    }

    const payload: CreateCustomerAddressPayload = {
      addressType: this.addressDraft.addressType,
      line1: this.addressDraft.line1.trim(),
      line2: this.optionalValue(this.addressDraft.line2),
      city: this.addressDraft.city.trim(),
      district: this.optionalValue(this.addressDraft.district),
      region: this.optionalValue(this.addressDraft.region),
      postalCode: this.optionalValue(this.addressDraft.postalCode),
      countryCode: this.addressDraft.countryCode.trim().toUpperCase(),
    };

    this.isUpdatingAddress.set(true);
    this.addressError.set(null);
    this.addressSuccess.set(null);
    this.api.updateAddress(customer.id, addressId, payload).pipe(
      finalize(() => this.isUpdatingAddress.set(false)),
    ).subscribe({
      next: (address) => {
        this.addresses.update((addresses) =>
          addresses.map((item) => item.id === address.id ? address : item),
        );
        this.editingAddressId.set(null);
        this.addressSuccess.set('Address updated.');
      },
      error: (error: unknown) => this.addressError.set(this.describeRequestError(error)),
    });
  }

  protected startRelatedPartyEdit(party: CustomerRelatedParty): void {
    this.editingRelatedPartyId.set(party.id);
    this.relatedPartyDraft = {
      partyType: party.partyType,
      name: party.name,
      relationship: party.relationship,
      email: party.email ?? '',
      phone: party.phone ?? '',
    };
  }

  protected cancelRelatedPartyEdit(): void {
    this.editingRelatedPartyId.set(null);
  }

  protected updateRelatedParty(form: NgForm): void {
    const customer = this.selectedCustomer();
    const partyId = this.editingRelatedPartyId();
    if (!customer || !partyId || !this.canCreateCustomers() || form.invalid || this.isUpdatingRelatedParty()) {
      form.control.markAllAsTouched();
      return;
    }
    if (this.relatedPartyDraft.partyType === null) return;

    const payload: CreateCustomerRelatedPartyPayload = {
      partyType: this.relatedPartyDraft.partyType,
      name: this.relatedPartyDraft.name.trim(),
      relationship: this.relatedPartyDraft.relationship.trim(),
      email: this.optionalValue(this.relatedPartyDraft.email),
      phone: this.optionalValue(this.relatedPartyDraft.phone),
    };

    this.isUpdatingRelatedParty.set(true);
    this.relatedPartyError.set(null);
    this.relatedPartySuccess.set(null);
    this.api.updateRelatedParty(customer.id, partyId, payload).pipe(
      finalize(() => this.isUpdatingRelatedParty.set(false)),
    ).subscribe({
      next: (party) => {
        this.relatedParties.update((parties) =>
          parties.map((item) => item.id === party.id ? party : item),
        );
        this.editingRelatedPartyId.set(null);
        this.relatedPartySuccess.set('Related person updated.');
      },
      error: (error: unknown) => this.relatedPartyError.set(this.describeRequestError(error)),
    });
  }

  protected toggleAddressForm(): void {
    const opening = !this.showAddressForm();
    if (opening) {
      const firstAvailableType = this.availableAddressTypes()[0]?.value;
      if (firstAvailableType === undefined) return;
      this.addressDraft = this.createEmptyAddressDraft(firstAvailableType);
    }
    this.showAddressForm.set(opening);
    this.addressError.set(null);
    this.addressSuccess.set(null);
  }

  protected toggleRelatedPartyForm(): void {
    if (!this.showRelatedPartyForm()) {
      this.relatedPartyDraft = this.createEmptyRelatedPartyDraft();
    }
    this.showRelatedPartyForm.update((open) => !open);
    this.relatedPartyError.set(null);
    this.relatedPartySuccess.set(null);
  }

  protected addAddress(form: NgForm): void {
    const customer = this.selectedCustomer();
    if (!customer || !this.canCreateCustomers() || form.invalid || this.isAddingAddress()) {
      form.control.markAllAsTouched();
      return;
    }
    if (!this.availableAddressTypes().some((type) => type.value === this.addressDraft.addressType)) {
      this.addressError.set('An address of this type already exists for the customer.');
      return;
    }

    const payload: CreateCustomerAddressPayload = {
      addressType: this.addressDraft.addressType,
      line1: this.addressDraft.line1.trim(),
      line2: this.optionalValue(this.addressDraft.line2),
      city: this.addressDraft.city.trim(),
      district: this.optionalValue(this.addressDraft.district),
      region: this.optionalValue(this.addressDraft.region),
      postalCode: this.optionalValue(this.addressDraft.postalCode),
      countryCode: this.addressDraft.countryCode.trim().toUpperCase(),
    };
    const generation = this.organizationGeneration;
    const customerId = customer.id;
    const submitGeneration = ++this.addressSubmitGeneration;
    this.addressError.set(null);
    this.addressSuccess.set(null);
    this.isAddingAddress.set(true);

    this.api.addAddress(customerId, payload).pipe(
      finalize(() => {
        if (submitGeneration === this.addressSubmitGeneration) {
          this.isAddingAddress.set(false);
        }
      }),
    ).subscribe({
      next: (address) => {
        if (generation !== this.organizationGeneration ||
            this.selectedCustomerId() !== customerId) return;
        this.addresses.update((addresses) =>
          [...addresses, address].sort((left, right) => left.addressType - right.addressType),
        );
        this.addressDraft = this.createEmptyAddressDraft(
          this.availableAddressTypes()[0]?.value ?? CustomerAddressType.Present,
        );
        form.resetForm(this.addressDraft);
        this.showAddressForm.set(false);
        this.addressSuccess.set('Address saved for this customer.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration &&
            this.selectedCustomerId() === customerId) {
          this.addressError.set(this.describeRequestError(error));
        }
      },
    });
  }

  protected addRelatedParty(form: NgForm): void {
    const customer = this.selectedCustomer();
    if (!customer || !this.canCreateCustomers() || form.invalid || this.isAddingRelatedParty()) {
      form.control.markAllAsTouched();
      return;
    }
    if (this.relatedPartyDraft.partyType === null) {
      form.control.markAllAsTouched();
      return;
    }

    const payload: CreateCustomerRelatedPartyPayload = {
      partyType: this.relatedPartyDraft.partyType,
      name: this.relatedPartyDraft.name.trim(),
      relationship: this.relatedPartyDraft.relationship.trim(),
      email: this.optionalValue(this.relatedPartyDraft.email),
      phone: this.optionalValue(this.relatedPartyDraft.phone),
    };
    const generation = this.organizationGeneration;
    const customerId = customer.id;
    const submitGeneration = ++this.relatedPartySubmitGeneration;
    this.relatedPartyError.set(null);
    this.relatedPartySuccess.set(null);
    this.isAddingRelatedParty.set(true);

    this.api.addRelatedParty(customerId, payload).pipe(
      finalize(() => {
        if (submitGeneration === this.relatedPartySubmitGeneration) {
          this.isAddingRelatedParty.set(false);
        }
      }),
    ).subscribe({
      next: (relatedParty) => {
        if (generation !== this.organizationGeneration ||
            this.selectedCustomerId() !== customerId) return;
        this.relatedParties.update((parties) => [...parties, relatedParty]);
        this.relatedPartyDraft = this.createEmptyRelatedPartyDraft();
        form.resetForm(this.relatedPartyDraft);
        this.showRelatedPartyForm.set(false);
        this.relatedPartySuccess.set('Related person saved to this customer profile.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration &&
            this.selectedCustomerId() === customerId) {
          this.relatedPartyError.set(this.describeRequestError(error));
        }
      },
    });
  }

  protected submitReview(form: NgForm): void {
    const customer = this.selectedCustomer();
    if (!customer || !this.canReviewKyc() || form.invalid || this.isSubmittingReview()) {
      form.control.markAllAsTouched();
      return;
    }
    if (!this.reviewDraft.evidenceSummary.trim()) {
      this.reviewError.set('Evidence summary is required.');
      return;
    }

    const payload: CreateKycReviewPayload = {
      decision: this.reviewDraft.decision,
      evidenceSummary: this.reviewDraft.evidenceSummary.trim(),
      notes: this.optionalValue(this.reviewDraft.notes),
    };
    const generation = this.organizationGeneration;
    const customerId = customer.id;
    const submitGeneration = ++this.reviewSubmitGeneration;
    this.reviewError.set(null);
    this.reviewSuccess.set(null);
    this.isSubmittingReview.set(true);

    this.api.createKycReview(customerId, payload).pipe(
      finalize(() => {
        if (submitGeneration === this.reviewSubmitGeneration) {
          this.isSubmittingReview.set(false);
        }
      }),
    ).subscribe({
      next: (review) => {
        if (generation !== this.organizationGeneration ||
            this.selectedCustomerId() !== customerId) return;
        this.reviews.update((reviews) => [review, ...reviews]);
        this.customers.update((customers) =>
          customers.map((item) =>
            item.id === customerId
              ? { ...item, status: this.statusForDecision(review.decision) }
              : item,
          ),
        );
        this.reviewDraft = this.createEmptyReviewDraft();
        form.resetForm(this.reviewDraft);
        this.reviewSuccess.set('Review saved and customer status updated.');
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) {
          this.reviewError.set(this.describeRequestError(error));
        }
      },
    });
  }

  protected customerName(customer: CustomerSummary): string {
    if (customer.customerType === CustomerType.Organization) {
      return customer.organizationName || 'Unnamed organization';
    }
    return [customer.firstName, customer.lastName].filter(Boolean).join(' ') || 'Unnamed customer';
  }

  protected customerContact(customer: CustomerSummary): string {
    return customer.email || customer.phone || 'No contact details';
  }

  protected statusLabel(status: CustomerStatus): string {
    switch (status) {
      case CustomerStatus.Verified: return 'Verified';
      case CustomerStatus.Rejected: return 'Rejected';
      case CustomerStatus.Suspended: return 'Suspended';
      default: return 'Pending KYC';
    }
  }

  protected statusClasses(status: CustomerStatus): string {
    switch (status) {
      case CustomerStatus.Verified:
        return 'border-success/30 bg-success/10 text-success';
      case CustomerStatus.Rejected:
      case CustomerStatus.Suspended:
        return 'border-secondary/40 bg-secondary/15 text-foreground';
      default:
        return 'border-primary/20 bg-accent text-primary';
    }
  }

  protected decisionLabel(decision: CustomerKycDecision): string {
    switch (decision) {
      case CustomerKycDecision.Approved: return 'Approved';
      case CustomerKycDecision.Rejected: return 'Rejected';
      default: return 'More information required';
    }
  }

  protected addressTypeLabel(type: CustomerAddressType): string {
    return this.addressTypes.find((addressType) => addressType.value === type)?.label ?? 'Other';
  }

  protected relatedPartyTypeLabel(type: CustomerRelatedPartyType): string {
    return this.relatedPartyTypes.find((partyType) => partyType.value === type)?.label ?? 'Related person';
  }

  protected documentSizeLabel(sizeBytes: number): string {
    if (sizeBytes < 1024) return `${sizeBytes} B`;
    if (sizeBytes < 1024 * 1024) return `${(sizeBytes / 1024).toFixed(1)} KiB`;
    return `${(sizeBytes / (1024 * 1024)).toFixed(1)} MiB`;
  }

  protected activityLabel(type: CustomerActivityType): string {
    switch (type) {
      case CustomerActivityType.CustomerProfileCreated: return 'Customer profile created';
      case CustomerActivityType.CustomerAddressAdded: return 'Address added';
      case CustomerActivityType.CustomerRelatedPartyAdded: return 'Related person added';
      case CustomerActivityType.CustomerProfileUpdated: return 'Customer profile updated';
      case CustomerActivityType.CustomerAddressUpdated: return 'Address updated';
      case CustomerActivityType.CustomerRelatedPartyUpdated: return 'Related person updated';
      case CustomerActivityType.KycReviewApproved: return 'KYC review approved';
      case CustomerActivityType.KycReviewRejected: return 'KYC review rejected';
      case CustomerActivityType.KycReviewMoreInformationRequested:
        return 'KYC information requested';
      case CustomerActivityType.CustomerDocumentUploaded: return 'Document uploaded';
      case CustomerActivityType.CustomerDocumentDownloaded: return 'Document downloaded';
      case CustomerActivityType.MembershipApplicationDraftCreated:
        return 'Membership application draft created';
      case CustomerActivityType.MembershipApplicationSubmitted:
        return 'Membership application submitted';
      case CustomerActivityType.MembershipApplicationApproved:
        return 'Membership application approved';
      case CustomerActivityType.MembershipApplicationRejected:
        return 'Membership application rejected';
      default: return 'Customer activity recorded';
    }
  }

  protected customerTypeLabel(type: CustomerType): string {
    return type === CustomerType.Organization ? 'Organization' : 'Individual';
  }

  private loadCustomers(generation: number): void {
    const listGeneration = ++this.customerListGeneration;
    this.isLoadingCustomers.set(true);
    this.api.listPage(this.page(), this.pageSize, this.appliedSearchTerm()).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration &&
            listGeneration === this.customerListGeneration) this.isLoadingCustomers.set(false);
      }),
    ).subscribe({
      next: (result) => {
        if (generation !== this.organizationGeneration ||
            listGeneration !== this.customerListGeneration) return;
        this.customers.set(result.items);
        this.totalCount.set(result.totalCount);
        this.selectedCustomerId.set(null);
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration &&
            listGeneration === this.customerListGeneration) {
          this.pageError.set(this.describeRequestError(error));
        }
      },
    });
  }

  private loadCustomerProfile(generation: number, customerId: string): void {
    this.isLoadingProfile.set(true);
    this.api.getById(customerId).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration) this.isLoadingProfile.set(false);
      }),
    ).subscribe({
      next: (customer) => {
        if (generation !== this.organizationGeneration) return;
        this.customers.set([customer]);
        this.totalCount.set(1);
        this.selectedCustomerId.set(customer.id);
        this.selectCustomer(customer.id);
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration) {
          this.pageError.set(this.describeRequestError(error));
        }
      },
    });
  }

  private loadReviews(customerId: string): void {
    const generation = this.organizationGeneration;
    const reviewGeneration = ++this.reviewGeneration;
    this.isLoadingReviews.set(true);
    this.api.listKycReviews(customerId).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration &&
            reviewGeneration === this.reviewGeneration) {
          this.isLoadingReviews.set(false);
        }
      }),
    ).subscribe({
      next: (reviews) => {
        if (generation === this.organizationGeneration &&
            reviewGeneration === this.reviewGeneration &&
            this.selectedCustomerId() === customerId) {
          this.reviews.set(reviews);
        }
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration &&
            reviewGeneration === this.reviewGeneration) {
          this.reviewError.set(this.describeRequestError(error));
        }
      },
    });
  }

  private loadAddresses(customerId: string): void {
    const generation = this.organizationGeneration;
    const addressGeneration = ++this.addressGeneration;
    this.isLoadingAddresses.set(true);
    this.api.listAddresses(customerId).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration &&
            addressGeneration === this.addressGeneration) {
          this.isLoadingAddresses.set(false);
        }
      }),
    ).subscribe({
      next: (addresses) => {
        if (generation === this.organizationGeneration &&
            addressGeneration === this.addressGeneration &&
            this.selectedCustomerId() === customerId) {
          this.addresses.set(addresses);
        }
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration &&
            addressGeneration === this.addressGeneration) {
          this.addressError.set(this.describeRequestError(error));
        }
      },
    });
  }

  private loadRelatedParties(customerId: string): void {
    const generation = this.organizationGeneration;
    const relatedPartyGeneration = ++this.relatedPartyGeneration;
    this.isLoadingRelatedParties.set(true);
    this.api.listRelatedParties(customerId).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration &&
            relatedPartyGeneration === this.relatedPartyGeneration) {
          this.isLoadingRelatedParties.set(false);
        }
      }),
    ).subscribe({
      next: (parties) => {
        if (generation === this.organizationGeneration &&
            relatedPartyGeneration === this.relatedPartyGeneration &&
            this.selectedCustomerId() === customerId) {
          this.relatedParties.set(parties);
        }
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration &&
            relatedPartyGeneration === this.relatedPartyGeneration) {
          this.relatedPartyError.set(this.describeRequestError(error));
        }
      },
    });
  }

  private loadDocuments(customerId: string): void {
    const generation = this.organizationGeneration;
    const documentGeneration = ++this.documentGeneration;
    this.isLoadingDocuments.set(true);
    this.api.listDocuments(customerId).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration &&
            documentGeneration === this.documentGeneration) {
          this.isLoadingDocuments.set(false);
        }
      }),
    ).subscribe({
      next: (documents) => {
        if (generation === this.organizationGeneration &&
            documentGeneration === this.documentGeneration &&
            this.selectedCustomerId() === customerId) {
          this.documents.set(documents);
          const photo = documents.find((document) =>
            /^image\/(jpeg|png)$/i.test(document.contentType),
          );
          if (photo) this.loadProfilePhoto(customerId, photo.id);
          else this.clearProfilePhoto();
        }
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration &&
            documentGeneration === this.documentGeneration) {
          this.documentLoadError.set(this.describeRequestError(error));
        }
      },
    });
  }

  private loadCustomerActivity(customerId: string): void {
    const generation = this.organizationGeneration;
    const activityGeneration = ++this.customerActivityGeneration;
    this.isLoadingCustomerActivity.set(true);
    this.api.listActivity(customerId).pipe(
      finalize(() => {
        if (generation === this.organizationGeneration &&
            activityGeneration === this.customerActivityGeneration) {
          this.isLoadingCustomerActivity.set(false);
        }
      }),
    ).subscribe({
      next: (activities) => {
        if (generation === this.organizationGeneration &&
            activityGeneration === this.customerActivityGeneration &&
            this.selectedCustomerId() === customerId) {
          this.customerActivities.set(activities);
        }
      },
      error: (error: unknown) => {
        if (generation === this.organizationGeneration &&
            activityGeneration === this.customerActivityGeneration) {
          this.customerActivityError.set(this.describeRequestError(error));
        }
      },
    });
  }

  private statusForDecision(decision: CustomerKycDecision): CustomerStatus {
    switch (decision) {
      case CustomerKycDecision.Approved: return CustomerStatus.Verified;
      case CustomerKycDecision.Rejected: return CustomerStatus.Rejected;
      default: return CustomerStatus.PendingKyc;
    }
  }

  private optionalValue(value: string): string | null {
    const trimmed = value.trim();
    return trimmed || null;
  }

  private describeRequestError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 0) return 'The service could not be reached. Check the connection and try again.';
      if (error.status === 401 || error.status === 403) {
        return 'Your session or role does not allow this action. Refresh your session or contact an administrator.';
      }
      if (error.status === 413) return 'The document exceeds the 3 MiB upload limit.';
      if (error.status === 415) return 'Only PDF, JPEG, and PNG documents are accepted.';
      if (error.status === 422) return 'The document failed the malware scan and was not stored.';
      if (error.status === 503) return 'Document scanning is temporarily unavailable. Try again later.';
      if (error.status === 409 && typeof error.error === 'string') return error.error;
      return `The request failed (HTTP ${error.status}). Check the details and try again.`;
    }
    return 'The request could not be completed. Try again.';
  }

  private createEmptyCustomerEditDraft(): CustomerEditDraft {
    return {
      branchId: this.branchOptions.assignedBranchId(),
      customerType: CustomerType.Individual,
      organizationName: '',
      firstName: '',
      lastName: '',
      dateOfBirth: '',
      nationalId: '',
      passportNumber: '',
      address: '',
      email: '',
      phone: '',
    };
  }

  private createEmptyCustomerDraft(): CustomerDraft {
    return {
      branchId: this.branchOptions.assignedBranchId(),
      customerType: CustomerType.Individual,
      organizationName: '',
      firstName: '',
      lastName: '',
      dateOfBirth: '',
      nationalId: '',
      passportNumber: '',
      address: '',
      email: '',
      phone: '',
    };
  }

  private createEmptyReviewDraft(): ReviewDraft {
    return {
      decision: CustomerKycDecision.Approved,
      evidenceSummary: '',
      notes: '',
    };
  }

  private createEmptyAddressDraft(
    addressType = CustomerAddressType.Present,
  ): AddressDraft {
    return {
      addressType,
      line1: '',
      line2: '',
      city: '',
      district: '',
      region: '',
      postalCode: '',
      countryCode: '',
    };
  }

  private createEmptyRelatedPartyDraft(): RelatedPartyDraft {
    return {
      partyType: null,
      name: '',
      relationship: '',
      email: '',
      phone: '',
    };
  }
}
