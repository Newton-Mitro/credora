import { DOCUMENT } from '@angular/common';
import { inject, Injectable, signal } from '@angular/core';
import { AbstractControl, FormArray, FormGroup } from '@angular/forms';

@Injectable({ providedIn: 'root' })
export class FormValidationService {
  private readonly document = inject(DOCUMENT);
  private readonly forms = new WeakMap<HTMLFormElement, AbstractControl>();
  private submittedForm: HTMLFormElement | null = null;
  private submittedAt = 0;
  readonly refreshVersion = signal(0);

  constructor() {
    this.document.addEventListener('submit', this.captureSubmittedForm, true);
  }

  registerForm(formElement: HTMLFormElement, form: AbstractControl): void {
    this.forms.set(formElement, form);
  }

  claimSubmittedForm(): AbstractControl | null {
    const formElement = this.submittedForm;
    this.submittedForm = null;
    if (!formElement || Date.now() - this.submittedAt > 2000) return null;
    return this.forms.get(formElement) ?? null;
  }

  applyServerErrors(form: AbstractControl | null, response: unknown): void {
    if (!(form instanceof FormGroup) || typeof response !== 'object' || response === null) return;

    const errors = (response as { errors?: unknown }).errors;
    if (typeof errors !== 'object' || errors === null || Array.isArray(errors)) return;

    for (const [fieldPath, messages] of Object.entries(errors)) {
      if (!Array.isArray(messages)) continue;
      const message = messages.find(
        (item): item is string => typeof item === 'string' && item.trim().length > 0,
      );
      if (!message) continue;

      const fieldName = this.normalizeFieldName(fieldPath.split('.').at(-1) ?? '');
      if (!fieldName) continue;

      const control = this.findControl(form, fieldName);
      if (control) control.setErrors({ ...control.errors, server: message });
    }
    this.refreshVersion.update((version) => version + 1);
  }

  private readonly captureSubmittedForm = (event: Event): void => {
    const target = event.target as HTMLFormElement | null;
    if (!target || target.tagName !== 'FORM') return;

    const form = this.forms.get(target);
    this.submittedForm = form?.valid ? target : null;
    this.submittedAt = Date.now();
    this.refreshVersion.update((version) => version + 1);
  };

  private findControl(form: AbstractControl, name: string): AbstractControl | null {
    if (form instanceof FormGroup) {
      for (const [key, control] of Object.entries(form.controls)) {
        if (this.normalizeFieldName(key) === name) return control;
        const nested = this.findControl(control, name);
        if (nested) return nested;
      }
    } else if (form instanceof FormArray) {
      for (const control of form.controls) {
        const nested = this.findControl(control, name);
        if (nested) return nested;
      }
    }
    return null;
  }

  private normalizeFieldName(name: string): string {
    return name
      .replace(/[-_]\d+$/, '')
      .replace(/\[\d+\]/g, '')
      .replace(/[^a-z0-9]/gi, '')
      .toLowerCase();
  }
}
