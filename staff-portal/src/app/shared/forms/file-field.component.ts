import { booleanAttribute, Component, ElementRef, forwardRef, Input, ViewChild } from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

@Component({
  selector: 'app-file-field',
  standalone: true,
  templateUrl: './file-field.component.html',
  providers: [{
    provide: NG_VALUE_ACCESSOR,
    useExisting: forwardRef(() => FileFieldComponent),
    multi: true,
  }],
  host: { class: 'block min-w-0', '[attr.id]': 'null' },
})
export class FileFieldComponent implements ControlValueAccessor {
  @Input({ required: true }) id = '';
  @Input() name = '';
  @Input() label = '';
  @Input() ariaLabel = '';
  @Input() accept = '';
  @Input() hint = '';
  @Input({ transform: booleanAttribute }) disabled = false;
  @ViewChild('fileInput') private fileInput?: ElementRef<HTMLInputElement>;

  protected value: File | null = null;
  private controlDisabled = false;
  private onChange: (value: unknown) => void = () => {};
  private onTouched: () => void = () => {};

  protected get isDisabled(): boolean {
    return this.disabled || this.controlDisabled;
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

  protected clearValue(): void {
    if (this.fileInput) this.fileInput.nativeElement.value = '';
    this.value = null;
    this.onChange(null);
    this.onTouched();
  }

  protected markTouched(): void {
    this.onTouched();
  }
}
