import {
  booleanAttribute,
  Component,
  ElementRef,
  EventEmitter,
  forwardRef,
  inject,
  Injector,
  Input,
  numberAttribute,
  OnInit,
  OnChanges,
  Output,
  SimpleChanges,
} from '@angular/core';
import {
  AbstractControl,
  ControlValueAccessor,
  NG_VALIDATORS,
  NG_VALUE_ACCESSOR,
  ValidationErrors,
  Validator,
  Validators,
} from '@angular/forms';
import { FieldValidationState } from './field-validation';
import { FormValidationService } from './form-validation.service';

export type TextFieldType =
  | 'text'
  | 'email'
  | 'password'
  | 'number'
  | 'tel'
  | 'url'
  | 'search'
  | 'date'
  | 'time'
  | 'datetime-local'
  | 'color';

@Component({
  selector: 'app-text-field',
  standalone: true,
  templateUrl: './text-field.component.html',
  providers: [{
    provide: NG_VALUE_ACCESSOR,
    useExisting: forwardRef(() => TextFieldComponent),
    multi: true,
  }, {
    provide: NG_VALIDATORS,
    useExisting: forwardRef(() => TextFieldComponent),
    multi: true,
  }],
  host: { class: 'block min-w-0', '[attr.id]': 'null' },
})
export class TextFieldComponent implements ControlValueAccessor, Validator, OnChanges, OnInit {
  @Input({ required: true }) id = '';
  @Input() name = '';
  @Input() label = '';
  @Input() type: TextFieldType = 'text';
  @Input() placeholder = '';
  @Input() autocomplete = '';
  @Input() inputMode = '';
  @Input() hint = '';
  @Input() describedBy = '';
  @Input() controlClass = '';
  @Input() labelClass = '';
  @Input() ariaLabel = '';
  @Input({ transform: booleanAttribute }) required = false;
  @Input({ transform: booleanAttribute }) disabled = false;
  @Input({ transform: booleanAttribute }) uppercase = false;
  @Input({ transform: booleanAttribute }) invalid = false;
  @Input() min: string | number | null = null;
  @Input() max: string | number | null = null;
  @Input({ transform: numberAttribute }) minlength: number | null = null;
  @Input({ transform: numberAttribute }) maxlength: number | null = null;
  @Input() pattern = '';
  @Input() step: string | number | null = null;
  @Output() inputEvent = new EventEmitter<Event>();
  protected readonly validationState = new FieldValidationState(
    inject(Injector),
    inject(ElementRef),
    inject(FormValidationService),
  );

  protected value = '';
  private controlDisabled = false;
  private onChange: (value: unknown) => void = () => {};
  private onTouched: () => void = () => {};
  private onValidatorChange: () => void = () => {};

  protected get isDisabled(): boolean {
    return this.disabled || this.controlDisabled;
  }

  protected get describedByIds(): string | null {
    const ids = [
      this.describedBy,
      this.hint ? `${this.id}-hint` : '',
      this.validationState.message ? `${this.id}-error` : '',
    ].filter(Boolean);
    return ids.length ? ids.join(' ') : null;
  }

  ngOnInit(): void {
    this.validationState.initialize();
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['type'] || changes['min'] || changes['max']) this.onValidatorChange();
  }

  writeValue(value: unknown): void {
    this.value = value === null || value === undefined ? '' : String(value);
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

  validate(control: AbstractControl): ValidationErrors | null {
    if (control.value === null || control.value === undefined || control.value === '') return null;
    if (this.type === 'email') return Validators.email(control);
    if (this.type !== 'number') return null;

    const value = typeof control.value === 'number' ? control.value : Number(control.value);
    if (!Number.isFinite(value)) return { number: true };

    const errors: ValidationErrors = {};
    if (this.min !== null && value < Number(this.min)) {
      errors['min'] = { min: Number(this.min), actual: value };
    }
    if (this.max !== null && value > Number(this.max)) {
      errors['max'] = { max: Number(this.max), actual: value };
    }
    return Object.keys(errors).length > 0 ? errors : null;
  }

  registerOnValidatorChange(fn: () => void): void {
    this.onValidatorChange = fn;
  }

  protected updateValue(event: Event): void {
    const input = event.target as HTMLInputElement;
    this.value = input.value;
    this.onChange(this.type === 'number'
      ? input.value === '' ? null : input.valueAsNumber
      : input.value);
    this.inputEvent.emit(event);
  }

  protected markTouched(): void {
    this.onTouched();
  }
}
