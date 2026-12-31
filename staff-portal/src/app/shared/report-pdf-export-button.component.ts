import { Component, computed, inject, input, signal } from '@angular/core';
import { AuthService } from '../auth/auth.service';
import { PreparedReportPdf, ReportPdfSection, ReportPdfService } from './report-pdf.service';

@Component({
  selector: 'app-report-pdf-export-button',
  template: `
    <div class="flex flex-wrap items-center justify-end gap-x-3 gap-y-1">
      <button
        type="button"
        class="inline-flex min-h-10 items-center gap-2 rounded-xl border border-primary bg-primary px-4 py-2 text-sm font-semibold text-primary-foreground shadow-sm transition hover:opacity-90 focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-primary disabled:cursor-wait disabled:opacity-60"
        [disabled]="disabled() || exporting()"
        (click)="downloadPdf()"
      >{{ exporting() ? 'Preparing PDF…' : 'Download PDF' }}</button>
      @if (errorMessage()) {
        <p class="m-0 text-xs text-danger" role="alert">{{ errorMessage() }}</p>
      }
    </div>
  `,
})
export class ReportPdfExportButtonComponent {
  private readonly auth = inject(AuthService);
  private readonly pdf = inject(ReportPdfService);

  readonly title = input.required<string>();
  readonly context = input('');
  readonly sections = input<readonly ReportPdfSection[]>([]);
  readonly prepare = input<(() => Promise<PreparedReportPdf>) | null>(null);
  readonly disabled = input(false);
  protected readonly exporting = signal(false);
  protected readonly errorMessage = signal<string | null>(null);
  private readonly organizationName = computed(() => {
    const organizationId = this.auth.activeOrganizationId();
    return this.auth.currentUser()?.organizations.find((organization) => organization.id === organizationId)?.name
      ?? 'Organization';
  });

  protected async downloadPdf(): Promise<void> {
    if (this.disabled() || this.exporting()) return;
    this.exporting.set(true);
    this.errorMessage.set(null);
    try {
      const prepared = this.prepare()
        ? await this.prepare()!()
        : { context: this.context(), sections: [...this.sections()] };
      await this.pdf.download(this.title(), this.organizationName(), prepared.context, prepared.sections);
    } catch (error: unknown) {
      this.errorMessage.set(error instanceof Error
        ? error.message
        : 'An unexpected error occurred while creating the PDF.');
    } finally {
      this.exporting.set(false);
    }
  }
}
