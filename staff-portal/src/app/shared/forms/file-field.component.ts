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
  ViewChild,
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
  selector: 'app-file-field',
  standalone: true,
  templateUrl: './file-field.component.html',
  providers: [{
    provide: NG_VALUE_ACCESSOR,
    useExisting: forwardRef(() => FileFieldComponent),
    multi: true,
  }, {
    provide: NG_VALIDATORS,
    useExisting: forwardRef(() => FileFieldComponent),
    multi: true,
  }],
  host: { class: 'block min-w-0', '[attr.id]': 'null' },
})
export class FileFieldComponent implements ControlValueAccessor, Validator, OnInit, OnChanges {
  @Input({ required: true }) id = '';
  @Input() name = '';
  @Input() label = '';
  @Input() ariaLabel = '';
  @Input() accept = '';
  @Input() hint = '';
  @Input({ transform: booleanAttribute }) required = false;
  @Input({ transform: booleanAttribute }) disabled = false;
  @ViewChild('fileInput') private fileInput?: ElementRef<HTMLInputElement>;
  protected readonly validationState = new FieldValidationState(
    inject(Injector),
    inject(ElementRef),
    inject(FormValidationService),
  );

  protected value: File | null = null;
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
    return this.required && !control.value ? { required: true } : null;
  }

  registerOnValidatorChange(fn: () => void): void {
    this.onValidatorChange = fn;
  }

  writeValue(value: unknown): void {
    this.value = typeof File !== 'undefined' && value instanceof File ? value : null;
    if (!this.value && this.fileInput) this.fileInput.nativeElement.value = '';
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
    this.value = (event.target as HTMLInputElement).files?.item(0) ?? null;
    this.onChange(this.value);
  }

  clear(): void {
    if (this.fileInput) this.fileInput.nativeElement.value = '';
    this.value = null;
    this.onChange(null);
    this.onTouched();
  }

  protected markTouched(): void {
    this.onTouched();
  }
}
