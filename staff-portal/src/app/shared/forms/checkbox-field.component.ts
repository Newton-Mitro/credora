import {
  booleanAttribute,
  Component,
  ElementRef,
  forwardRef,
  inject,
  Injector,
  Input,
  OnChanges,
  OnInit,
  SimpleChanges,
} from '@angular/core';
import {
  AbstractControl,
  ControlValueAccessor,
  NG_VALIDATORS,
  NG_VALUE_ACCESSOR,
  ValidationErrors,
  Validator,
} from '@angular/forms';
import { FieldValidationState } from './field-validation';
import { FormValidationService } from './form-validation.service';

@Component({
  selector: 'app-checkbox-field',
  standalone: true,
  templateUrl: './checkbox-field.component.html',
  providers: [{
    provide: NG_VALUE_ACCESSOR,
    useExisting: forwardRef(() => CheckboxFieldComponent),
    multi: true,
  }, {
    provide: NG_VALIDATORS,
    useExisting: forwardRef(() => CheckboxFieldComponent),
    multi: true,
  }],
  host: { class: 'block min-w-0', '[attr.id]': 'null' },
})
export class CheckboxFieldComponent implements ControlValueAccessor, Validator, OnInit, OnChanges {
  @Input({ required: true }) id = '';
  @Input() name = '';
  @Input() label = '';
  @Input() hint = '';
  @Input() ariaLabel = '';
  @Input() labelClass = '';
  @Input() controlClass = '';
  @Input({ transform: booleanAttribute }) required = false;
  @Input({ transform: booleanAttribute }) disabled = false;
  @Input({ transform: booleanAttribute }) switch = false;
  protected readonly validationState = new FieldValidationState(
    inject(Injector),
    inject(ElementRef),
    inject(FormValidationService),
  );

  protected checked = false;
  private controlDisabled = false;
  private onChange: (value: unknown) => void = () => {};
  private onTouched: () => void = () => {};
  private onValidatorChange: () => void = () => {};

  protected get isDisabled(): boolean {
    return this.disabled || this.controlDisabled;
  }

  protected get describedByIds(): string | null {
    const ids = [
      this.hint ? `${this.id}-hint` : '',
      this.validationState.message ? `${this.id}-error` : '',
    ].filter(Boolean);
    return ids.length ? ids.join(' ') : null;
  }

  ngOnInit(): void {
    this.validationState.initialize();
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['required']) this.onValidatorChange();
  }

  validate(control: AbstractControl): ValidationErrors | null {
    return this.required && control.value !== true ? { required: true } : null;
  }

  registerOnValidatorChange(fn: () => void): void {
    this.onValidatorChange = fn;
  }

  writeValue(value: unknown): void {
    this.checked = value === true;
  }

  registerOnChange(fn: (value: unknown) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(disabled: boolean): void {
    this.controlDisabled = disabled;
  }

  protected updateValue(event: Event): void {
    this.checked = (event.target as HTMLInputElement).checked;
    this.onChange(this.checked);
  }

  protected markTouched(): void {
    this.onTouched();
  }
}
