import {
  booleanAttribute,
  Component,
  forwardRef,
  Input,
  numberAttribute,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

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
export class TextareaFieldComponent implements ControlValueAccessor {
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

  protected value = '';
  private controlDisabled = false;
  private onChange: (value: unknown) => void = () => {};
  private onTouched: () => void = () => {};

  protected get isDisabled(): boolean {
    return this.disabled || this.controlDisabled;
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
