import {
  Directive,
  DoCheck,
  ElementRef,
  HostBinding,
  inject,
  Injector,
  OnDestroy,
  OnInit,
  Renderer2,
} from '@angular/core';
import { AbstractControl, FormGroupDirective, NgControl, NgForm } from '@angular/forms';
import { getFieldValidationMessage } from './field-validation';
import { FormValidationService } from './form-validation.service';

let nextErrorId = 0;

@Directive({
  selector:
    'input:not([type="hidden"])[ngModel],input:not([type="hidden"])[formControlName],input:not([type="hidden"])[formControl],select[ngModel],select[formControlName],select[formControl],textarea[ngModel],textarea[formControlName],textarea[formControl]',
  standalone: true,
})
export class FieldValidationDirective implements DoCheck, OnDestroy, OnInit {
  private readonly injector = inject(Injector);
  private readonly host = inject(
    ElementRef<HTMLInputElement | HTMLSelectElement | HTMLTextAreaElement>,
  );
  private readonly renderer = inject(Renderer2);
  private readonly validation = inject(FormValidationService);
  private control: AbstractControl | null = null;
  private ngForm: NgForm | null = null;
  private formGroup: FormGroupDirective | null = null;
  private errorElement: HTMLSpanElement | null = null;
  private originalAriaLabel = '';
  private originalDescribedBy = '';
  private labelText = '';
  private readonly errorId = `field-validation-error-${++nextErrorId}`;

  @HostBinding('attr.aria-invalid')
  get ariaInvalid(): string | null {
    return this.message ? 'true' : null;
  }

  @HostBinding('attr.aria-describedby')
  get describedBy(): string | null {
    const ids = [this.originalDescribedBy, this.message ? this.errorId : ''].filter(Boolean);
    return ids.length ? ids.join(' ') : null;
  }

  private get message(): string | null {
    this.validation.refreshVersion();
    const submitted = this.ngForm?.submitted || this.formGroup?.submitted || false;
    return getFieldValidationMessage(this.control, Boolean(this.control?.touched || submitted));
  }

  ngOnInit(): void {
    const label = this.host.nativeElement.labels?.[0] ?? this.host.nativeElement.closest('label');
    this.originalAriaLabel = this.host.nativeElement.getAttribute('aria-label') ?? '';
    this.originalDescribedBy = this.host.nativeElement.getAttribute('aria-describedby') ?? '';
    this.labelText = label?.textContent?.trim().replace(/\s+/g, ' ') ?? '';
    this.control =
      this.injector.get(NgControl, null, { self: true, optional: true })?.control ?? null;
    this.ngForm = this.injector.get(NgForm, null, { skipSelf: true, optional: true });
    this.formGroup = this.injector.get(FormGroupDirective, null, {
      skipSelf: true,
      optional: true,
    });

    const formElement = this.host.nativeElement.closest('form');
    const form = this.ngForm?.form ?? this.formGroup?.form;
    if (formElement && form) this.validation.registerForm(formElement, form);
  }

  ngDoCheck(): void {
    const message = this.message;
    if (message) {
      if (!this.errorElement) this.createErrorElement();
      this.renderer.setProperty(this.errorElement, 'textContent', message);
      if (!this.originalAriaLabel && this.labelText) {
        this.renderer.setAttribute(this.host.nativeElement, 'aria-label', this.labelText);
      }
      this.renderer.addClass(this.host.nativeElement, 'border-secondary');
      this.renderer.addClass(this.host.nativeElement, 'focus-visible:border-secondary');
      this.renderer.addClass(this.host.nativeElement, 'focus-visible:ring-secondary');
    } else {
      this.removeErrorElement();
      if (!this.originalAriaLabel) {
        this.renderer.removeAttribute(this.host.nativeElement, 'aria-label');
      }
      this.renderer.removeClass(this.host.nativeElement, 'border-secondary');
      this.renderer.removeClass(this.host.nativeElement, 'focus-visible:border-secondary');
      this.renderer.removeClass(this.host.nativeElement, 'focus-visible:ring-secondary');
    }
  }

  ngOnDestroy(): void {
    this.removeErrorElement();
  }

  private createErrorElement(): void {
    this.errorElement = this.renderer.createElement('span');
    this.renderer.setAttribute(this.errorElement, 'id', this.errorId);
    this.renderer.setAttribute(this.errorElement, 'role', 'alert');
    this.renderer.addClass(this.errorElement, 'mt-1.5');
    this.renderer.addClass(this.errorElement, 'block');
    this.renderer.addClass(this.errorElement, 'text-xs');
    this.renderer.addClass(this.errorElement, 'font-normal');
    this.renderer.addClass(this.errorElement, 'leading-5');
    this.renderer.addClass(this.errorElement, 'text-secondary');

    const label = this.host.nativeElement.labels?.[0] ?? this.host.nativeElement.closest('label');
    if (label) {
      this.renderer.appendChild(label, this.errorElement);
      return;
    }

    const parent = this.host.nativeElement.parentNode;
    if (parent)
      this.renderer.insertBefore(parent, this.errorElement, this.host.nativeElement.nextSibling);
  }

  private removeErrorElement(): void {
    const parent = this.errorElement?.parentNode;
    if (parent && this.errorElement) this.renderer.removeChild(parent, this.errorElement);
    this.errorElement = null;
  }
}
