import { booleanAttribute, Component, forwardRef, Input } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

@Component({
  selector: 'app-checkbox-field',
  standalone: true,
  templateUrl: './checkbox-field.component.html',
  providers: [{
    provide: NG_VALUE_ACCESSOR,
    useExisting: forwardRef(() => CheckboxFieldComponent),
    multi: true,
  }],
  host: { class: 'block min-w-0', '[attr.id]': 'null' },
})
export class CheckboxFieldComponent implements ControlValueAccessor {
  @Input({ required: true }) id = '';
  @Input() name = '';
  @Input() label = '';
  @Input() hint = '';
  @Input({ transform: booleanAttribute }) required = false;
  @Input({ transform: booleanAttribute }) disabled = false;

  protected checked = false;
  private controlDisabled = false;
  private onChange: (value: unknown) => void = () => {};
  private onTouched: () => void = () => {};

  protected get isDisabled(): boolean {
    return this.disabled || this.controlDisabled;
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
