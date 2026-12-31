import { DatePipe, DecimalPipe, DOCUMENT } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Component, DestroyRef, computed, effect, inject, signal } from '@angular/core';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { finalize } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { IdentifierDisplayComponent } from '../shared/identifier-display.component';
import { MemberCertificate, MembersApiService } from './members-api.service';

@Component({
  selector: 'app-member-certificate-page',
  imports: [DatePipe, DecimalPipe, IdentifierDisplayComponent, RouterLink],
  templateUrl: './member-certificate-page.component.html',
})
export class MemberCertificatePageComponent {
  private readonly auth = inject(AuthService);
  private readonly api = inject(MembersApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly document = inject(DOCUMENT);
  private readonly destroyRef = inject(DestroyRef);
  private generation = 0;
  protected readonly isMembershipCard = this.route.snapshot.routeConfig?.path === ':id/card';
  protected readonly hasActiveOrganization = computed(() => !!this.auth.activeOrganizationId());
  protected readonly memberId = signal<string | null>(null);
  protected readonly certificate = signal<MemberCertificate | null>(null);
  protected readonly loading = signal(false);
  protected readonly errorMessage = signal<string | null>(null);

  constructor() {
    this.document.body.classList.add('member-print-page');
    this.destroyRef.onDestroy(() => this.document.body.classList.remove('member-print-page'));

    this.route.paramMap.pipe(takeUntilDestroyed()).subscribe((params) => {
      this.memberId.set(params.get('id'));
    });

    effect(() => {
      const organizationId = this.auth.activeOrganizationId();
      const memberId = this.memberId();
      const generation = ++this.generation;

      this.certificate.set(null);
      this.errorMessage.set(null);
      this.loading.set(false);
      if (!organizationId || !memberId) return;

      this.loading.set(true);
      this.api.getCertificate(memberId).pipe(
        finalize(() => {
          if (generation === this.generation) this.loading.set(false);
        }),
      ).subscribe({
        next: (certificate) => {
          if (generation === this.generation) this.certificate.set(certificate);
        },
        error: (error: unknown) => {
          if (generation === this.generation) this.errorMessage.set(this.describeError(error));
        },
      });
    });
  }

  protected printDocument(): void {
    this.document.defaultView?.print();
  }

  private describeError(error: unknown): string {
    if (error instanceof HttpErrorResponse) {
      if (error.status === 0) return 'The service could not be reached. Check the connection and try again.';
      if (error.status === 401 || error.status === 403) {
        return 'Your role does not allow reading member records.';
      }
      if (error.status === 404) return 'An active member was not found in the selected organization.';
      return `The certificate could not be loaded (HTTP ${error.status}).`;
    }
    return 'The certificate could not be loaded.';
  }
}
