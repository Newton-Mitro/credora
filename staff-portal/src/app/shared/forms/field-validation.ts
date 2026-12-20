import { ElementRef, Injector } from '@angular/core';
import { AbstractControl, FormGroupDirective, NgControl, NgForm } from '@angular/forms';
import { FormValidationService } from './form-validation.service';

export function getFieldValidationMessage(
  control: AbstractControl | null,
  visible: boolean,
): string | null {
  const errors = control?.errors;
  if (!errors) return null;

  const serverMessage = errors['server'];
  if (typeof serverMessage === 'string') return serverMessage;
  if (!visible) return null;
  if (errors['required'] || errors['requiredTrue']) return 'This field is required.';
  if (errors['email']) return 'Enter a valid email address.';
  if (errors['minlength']) {
    return `Enter at least ${errors['minlength'].requiredLength} characters.`;
  }
  if (errors['maxlength']) {
    return `Use no more than ${errors['maxlength'].requiredLength} characters.`;
  }
  if (errors['min']) return `Enter a value of at least ${errors['min'].min}.`;
  if (errors['max']) return `Enter a value no greater than ${errors['max'].max}.`;
  if (errors['pattern']) return 'Enter a value in the required format.';
  return 'Enter a valid value.';
}

export class FieldValidationState {
  private control: AbstractControl | null = null;
  private ngForm: NgForm | null = null;
  private formGroup: FormGroupDirective | null = null;

  constructor(
    private readonly injector: Injector,
    private readonly host: ElementRef<HTMLElement>,
    private readonly validation: FormValidationService,
  ) {}

  initialize(): void {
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

  get message(): string | null {
    this.validation.refreshVersion();
    const submitted = this.ngForm?.submitted || this.formGroup?.submitted || false;
    return getFieldValidationMessage(this.control, Boolean(this.control?.touched || submitted));
  }

  get invalid(): boolean {
    return this.message !== null;
  }
}
