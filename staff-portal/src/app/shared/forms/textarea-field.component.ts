import {
  booleanAttribute,
  Component,
  ElementRef,
  forwardRef,
  inject,
  Injector,
  Input,
  numberAttribute,
  OnInit,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { FieldValidationState } from './field-validation';
import { FormValidationService } from './form-validation.service';

@Component({
  selector: 'app-textarea-field',
  standalone: true,
  templateUrl: './textarea-field.component.html',
  providers: [{
    provide: NG_VALUE_ACCESSOR,
    useExisting: forwardRef(() => TextareaFieldComponent),
    multi: true,
  }],
  host: { class: 'block min-w-0', '[attr.id]': 'null' },
})
export class TextareaFieldComponent implements ControlValueAccessor, OnInit {
  @Input({ required: true }) id = '';
  @Input() name = '';
  @Input() label = '';
  @Input() ariaLabel = '';
  @Input() placeholder = '';
  @Input() hint = '';
  @Input() controlClass = '';
  @Input() labelClass = '';
  @Input({ transform: numberAttribute }) rows = 4;
  @Input({ transform: numberAttribute }) minlength: number | null = null;
  @Input({ transform: numberAttribute }) maxlength: number | null = null;
  @Input({ transform: booleanAttribute }) required = false;
  @Input({ transform: booleanAttribute }) disabled = false;
  protected readonly validationState = new FieldValidationState(
    inject(Injector),
    inject(ElementRef),
    inject(FormValidationService),
  );

  protected value = '';
  private controlDisabled = false;
  private onChange: (value: unknown) => void = () => {};
  private onTouched: () => void = () => {};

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

  writeValue(value: unknown): void {
    this.value = typeof value === 'string' ? value : '';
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
    this.value = (event.target as HTMLTextAreaElement).value;
    this.onChange(this.value);
  }

  protected markTouched(): void {
    this.onTouched();
  }
}
