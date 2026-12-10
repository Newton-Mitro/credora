import {
  booleanAttribute,
  Component,
  ElementRef,
  forwardRef,
  HostListener,
  inject,
  Input,
  OnChanges,
  SimpleChanges,
  ViewChild,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';

export interface SelectFieldOption {
  label: string;
  value: string | number | boolean;
  disabled?: boolean;
}

interface IndexedSelectFieldOption {
  index: number;
  option: SelectFieldOption;
}

@Component({
  selector: 'app-select-field',
  standalone: true,
  templateUrl: './select-field.component.html',
  providers: [
    {
      provide: NG_VALUE_ACCESSOR,
      useExisting: forwardRef(() => SelectFieldComponent),
      multi: true,
    },
  ],
  host: { class: 'block min-w-0' },
})
export class SelectFieldComponent implements ControlValueAccessor, OnChanges {
  @Input({ required: true }) id = '';
  @Input() name = '';
  @Input() label = '';
  @Input() options: readonly SelectFieldOption[] = [];
  @Input() placeholder = 'Select an option';
  @Input() searchPlaceholder = 'Filter options…';
  @Input() noResultsText = 'No matching options.';
  @Input() hint = '';
  @Input() controlClass = '';
  @Input({ transform: booleanAttribute }) searchable = true;
  @Input({ transform: booleanAttribute }) required = false;
  @Input({ transform: booleanAttribute }) disabled = false;

  protected selectedIndex = '';
  protected searchQuery = '';
  protected filteredOptions: IndexedSelectFieldOption[] = [];
  protected selectedOptionLabel = '';
  protected isOpen = false;
  protected activeOptionIndex = -1;
  private selectedValue: unknown;
  private controlDisabled = false;
  private readonly host = inject(ElementRef<HTMLElement>);
  private onChange: (value: unknown) => void = () => {};
  private onTouched: () => void = () => {};

  @ViewChild('trigger') private triggerButton?: ElementRef<HTMLButtonElement>;
  @ViewChild('searchInput') private searchInput?: ElementRef<HTMLInputElement>;

  protected get isDisabled(): boolean {
    return this.disabled || this.controlDisabled;
  }

  ngOnChanges(changes: SimpleChanges): void {
    if (changes['options']) {
      if (!this.showSearch) {
        this.searchQuery = '';
      }
      this.syncSelectedIndex();
      this.updateFilteredOptions();
      this.activeOptionIndex = this.findFirstEnabledOption();
    }
  }

  writeValue(value: unknown): void {
    this.selectedValue = value;
    this.syncSelectedIndex();
    this.updateFilteredOptions();
  }

  registerOnChange(fn: (value: unknown) => void): void {
    this.onChange = fn;
  }

  registerOnTouched(fn: () => void): void {
    this.onTouched = fn;
  }

  setDisabledState(disabled: boolean): void {
    this.controlDisabled = disabled;
    if (disabled) {
      this.isOpen = false;
    }
  }

  protected updateSearch(event: Event): void {
    this.searchQuery = (event.target as HTMLInputElement).value;
    this.updateFilteredOptions();
    this.activeOptionIndex = this.findFirstEnabledOption();
  }

  protected toggleDropdown(): void {
    if (this.isOpen) {
      this.closeDropdown();
      return;
    }

    this.openDropdown();
  }

  protected handleTriggerKeydown(event: KeyboardEvent): void {
    if (this.isOpen) {
      if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
        event.preventDefault();
        this.moveActiveOption(event.key === 'ArrowDown' ? 1 : -1);
      } else if (event.key === 'Home') {
        event.preventDefault();
        this.activeOptionIndex = this.findFirstEnabledOption();
      } else if (event.key === 'End') {
        event.preventDefault();
        this.activeOptionIndex = this.findLastEnabledOption();
      } else if (event.key === 'Enter' || event.key === ' ') {
        event.preventDefault();
        const entry = this.filteredOptions[this.activeOptionIndex];
        if (entry && !entry.option.disabled) {
          this.selectOption(entry);
        }
      } else if (event.key === 'Escape') {
        event.preventDefault();
        this.closeDropdown(true);
      }
    } else if (
      event.key === 'ArrowDown' ||
      event.key === 'ArrowUp' ||
      event.key === 'Enter' ||
      event.key === ' '
    ) {
      event.preventDefault();
      this.openDropdown();
    }
  }

  protected handleSearchKeydown(event: KeyboardEvent): void {
    if (event.key === 'ArrowDown' || event.key === 'ArrowUp') {
      event.preventDefault();
      this.moveActiveOption(event.key === 'ArrowDown' ? 1 : -1);
    } else if (event.key === 'Home') {
      event.preventDefault();
      this.activeOptionIndex = this.findFirstEnabledOption();
    } else if (event.key === 'End') {
      event.preventDefault();
      this.activeOptionIndex = this.findLastEnabledOption();
    } else if (event.key === 'Enter') {
      event.preventDefault();
      const entry = this.filteredOptions[this.activeOptionIndex];
      if (entry && !entry.option.disabled) {
        this.selectOption(entry);
      }
    } else if (event.key === 'Escape') {
      event.preventDefault();
      this.closeDropdown(true);
    } else if (event.key === 'Tab') {
      this.closeDropdown();
      this.onTouched();
    }
  }

  protected selectOption(entry: IndexedSelectFieldOption): void {
    if (entry.option.disabled) {
      return;
    }

    this.selectedValue = entry.option.value;
    this.selectedIndex = String(entry.index);
    this.searchQuery = '';
    this.updateFilteredOptions();
    this.activeOptionIndex = this.filteredOptions.findIndex(
      (option) => option.index === entry.index,
    );
    this.isOpen = false;
    this.onChange(this.selectedValue);
    this.onTouched();
    this.triggerButton?.nativeElement.focus();
  }

  protected setActiveOption(index: number): void {
    if (!this.filteredOptions[index]?.option.disabled) {
      this.activeOptionIndex = index;
    }
  }

  protected optionId(index: number): string {
    return `${this.id}-option-${index}`;
  }

  protected isSelectedOption(index: number): boolean {
    return String(index) === this.selectedIndex;
  }

  protected get activeOptionId(): string | null {
    const entry = this.filteredOptions[this.activeOptionIndex];
    return entry ? this.optionId(entry.index) : null;
  }

  protected get showSearch(): boolean {
    return this.searchable;
  }

  private syncSelectedIndex(): void {
    const index = this.options.findIndex((option) => Object.is(option.value, this.selectedValue));
    this.selectedIndex = index < 0 ? '' : String(index);
  }

  private updateFilteredOptions(): void {
    const query = this.searchQuery.trim().toLowerCase();
    this.filteredOptions = this.options
      .map((option, index) => ({ option, index }))
      .filter(({ option }) => option.label.toLowerCase().includes(query));
    const selectedOption = this.options[Number(this.selectedIndex)];
    this.selectedOptionLabel = selectedOption?.label ?? '';
  }

  @HostListener('document:click', ['$event'])
  private closeOnOutsideClick(event: MouseEvent): void {
    if (this.isOpen && !this.host.nativeElement.contains(event.target as Node)) {
      this.closeDropdown();
      this.onTouched();
    }
  }

  private openDropdown(): void {
    if (this.isDisabled) {
      return;
    }

    this.searchQuery = '';
    this.updateFilteredOptions();
    const selectedOptionIndex = this.filteredOptions.findIndex(
      (entry) => String(entry.index) === this.selectedIndex && !entry.option.disabled,
    );
    this.activeOptionIndex =
      selectedOptionIndex >= 0 ? selectedOptionIndex : this.findFirstEnabledOption();
    this.isOpen = true;
    if (this.showSearch) {
      setTimeout(() => this.searchInput?.nativeElement.focus());
    }
  }

  private closeDropdown(restoreFocus = false): void {
    this.isOpen = false;
    if (restoreFocus) {
      this.triggerButton?.nativeElement.focus();
    }
  }

  private moveActiveOption(direction: 1 | -1): void {
    const length = this.filteredOptions.length;
    if (length === 0) {
      this.activeOptionIndex = -1;
      return;
    }

    const start =
      this.activeOptionIndex < 0
        ? direction === 1
          ? 0
          : length - 1
        : (this.activeOptionIndex + direction + length) % length;
    for (let offset = 0; offset < length; offset += 1) {
      const index = (start + direction * offset + length) % length;
      if (!this.filteredOptions[index].option.disabled) {
        this.activeOptionIndex = index;
        return;
      }
    }
    this.activeOptionIndex = -1;
  }

  private findFirstEnabledOption(): number {
    return this.filteredOptions.findIndex((entry) => !entry.option.disabled);
  }

  private findLastEnabledOption(): number {
    for (let index = this.filteredOptions.length - 1; index >= 0; index -= 1) {
      if (!this.filteredOptions[index].option.disabled) {
        return index;
      }
    }
    return -1;
  }
}
