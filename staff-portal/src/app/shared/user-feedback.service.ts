import { DOCUMENT } from '@angular/common';
import { Injectable, inject } from '@angular/core';
import { HotToastService } from '@ngxpert/hot-toast';
import Swal from 'sweetalert2/dist/sweetalert2.esm.js';

@Injectable({ providedIn: 'root' })
export class UserFeedbackService {
  private readonly document = inject(DOCUMENT);
  private readonly toast = inject(HotToastService);
  private stylesPromise?: Promise<void>;

  success(message: string): void {
    this.toast.success(message, {
      style: {
        background: 'var(--credora-surface)',
        border: '1px solid var(--credora-border)',
        boxShadow: '0 12px 32px rgb(0 0 0 / 18%)',
        color: 'var(--credora-foreground)',
      },
      iconTheme: {
        primary: 'var(--credora-success)',
        secondary: 'var(--credora-surface)',
      },
      closeStyle: { color: 'var(--credora-muted)' },
    });
  }

  async confirm(title: string, text: string, confirmButtonText: string): Promise<boolean> {
    await this.loadSweetAlertStyles();
    const result = await Swal.fire({
      title,
      text,
      icon: 'warning',
      showCancelButton: true,
      confirmButtonText,
      cancelButtonText: 'Cancel',
      reverseButtons: true,
      focusCancel: true,
      buttonsStyling: false,
      customClass: {
        popup: 'credora-swal-popup',
        title: 'credora-swal-title',
        htmlContainer: 'credora-swal-content',
        confirmButton: 'credora-swal-confirm',
        cancelButton: 'credora-swal-cancel',
        actions: 'credora-swal-actions',
      },
    });

    return result.isConfirmed;
  }

  async requestReason(title: string, placeholder: string): Promise<string | null> {
    return this.requestText(
      title,
      '',
      'Reason',
      placeholder,
      'Reject transaction',
      true,
    );
  }

  async requestText(
    title: string,
    text: string,
    inputLabel: string,
    placeholder: string,
    confirmButtonText: string,
    required: boolean,
    maxLength?: number,
  ): Promise<string | null> {
    await this.loadSweetAlertStyles();
    const result = await Swal.fire<string>({
      title,
      text,
      input: 'textarea',
      inputLabel,
      inputPlaceholder: placeholder,
      inputAttributes: {
        'aria-label': placeholder,
        ...(maxLength === undefined ? {} : { maxlength: String(maxLength) }),
      },
      inputValidator: (value) => {
        if (required && !value.trim()) return 'A reason is required.';
        if (maxLength !== undefined && value.length > maxLength) {
          return `Use no more than ${maxLength} characters.`;
        }
        return undefined;
      },
      showCancelButton: true,
      confirmButtonText,
      cancelButtonText: 'Cancel',
      reverseButtons: true,
      focusCancel: true,
      buttonsStyling: false,
      customClass: {
        popup: 'credora-swal-popup',
        title: 'credora-swal-title',
        input: 'credora-swal-input',
        confirmButton: 'credora-swal-confirm',
        cancelButton: 'credora-swal-cancel',
        actions: 'credora-swal-actions',
      },
    });

    return result.isConfirmed ? result.value?.trim() ?? '' : null;
  }

  async requestTellerSessionClose(
    branchName: string,
    businessDate: string,
    expectedClosingCash: string,
    currencyCode: string,
  ): Promise<{ closingCash: string; varianceReason: string } | null> {
    await this.loadSweetAlertStyles();
    const result = await Swal.fire<{ closingCash: string; varianceReason: string }>({
      title: 'Close teller session?',
      text: `Close your teller session for ${branchName} on ${businessDate}? Expected cash: ${expectedClosingCash} ${currencyCode}.`,
      input: 'text',
      inputLabel: `Counted cash (${currencyCode})`,
      inputValue: expectedClosingCash,
      inputAttributes: {
        'aria-label': `Counted cash (${currencyCode})`,
        inputmode: 'decimal',
        maxlength: '19',
      },
      inputValidator: (value) =>
        /^[0-9]+(?:\.[0-9]{1,4})?$/.test(value) && value.length <= 19
          ? undefined
          : 'Enter a cash amount with up to 4 decimal places.',
      html: '<div class="credora-swal-fields"><label class="credora-swal-field-label" for="credora-variance-reason">Shortage / excess explanation</label><textarea id="credora-variance-reason" class="swal2-textarea credora-swal-input credora-swal-textarea" maxlength="500" placeholder="Optional explanation"></textarea></div>',
      showCancelButton: true,
      confirmButtonText: 'Close session',
      cancelButtonText: 'Cancel',
      reverseButtons: true,
      focusCancel: true,
      buttonsStyling: false,
      customClass: {
        popup: 'credora-swal-popup',
        title: 'credora-swal-title',
        htmlContainer: 'credora-swal-content',
        input: 'credora-swal-input',
        confirmButton: 'credora-swal-confirm',
        cancelButton: 'credora-swal-cancel',
        actions: 'credora-swal-actions',
      },
      preConfirm: () => {
        const reason = this.document.getElementById('credora-variance-reason');
        if (!(reason instanceof HTMLTextAreaElement)) {
          Swal.showValidationMessage('The variance explanation field is unavailable.');
          return false;
        }

        return {
          closingCash: Swal.getInput()?.value.trim() ?? '',
          varianceReason: reason.value.trim(),
        };
      },
    });

    return result.isConfirmed ? result.value ?? null : null;
  }

  private loadSweetAlertStyles(): Promise<void> {
    if (this.stylesPromise) return this.stylesPromise;

    this.stylesPromise = new Promise((resolve, reject) => {
      const stylesheet = this.document.createElement('link');
      stylesheet.rel = 'stylesheet';
      stylesheet.href = new URL('assets/sweetalert2.min.css', this.document.baseURI).toString();
      stylesheet.onload = () => resolve();
      stylesheet.onerror = () => {
        this.stylesPromise = undefined;
        reject(new Error('SweetAlert2 styles could not be loaded.'));
      };
      this.document.head.append(stylesheet);
    });

    return this.stylesPromise;
  }
}
