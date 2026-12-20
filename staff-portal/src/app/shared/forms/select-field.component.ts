import {
  booleanAttribute,
  Component,
  ElementRef,
  forwardRef,
  HostListener,
  inject,
  Injector,
  Input,
  OnInit,
  OnChanges,
  OnDestroy,
  SimpleChanges,
  ViewChild,
} from '@angular/core';
import { ControlValueAccessor, NG_VALUE_ACCESSOR } from '@angular/forms';
import { FieldValidationState } from './field-validation';
import { FormValidationService } from './form-validation.service';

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
  host: { class: 'block min-w-0', '[attr.id]': 'null' },
})
export class SelectFieldComponent implements ControlValueAccessor, OnChanges, OnDestroy, OnInit {
  @Input({ required: true }) id = '';
  @Input() name = '';
  @Input() label = '';
  @Input() labelClass = '';
  @Input() options: readonly SelectFieldOption[] = [];
  @Input() placeholder = 'Select an option';
  @Input() searchPlaceholder = 'Filter options…';
  @Input() noResultsText = 'No matching options.';
  @Input() hint = '';
  @Input() describedBy = '';
  @Input() ariaLabel = '';
  @Input() controlClass = '';
  @Input({ transform: booleanAttribute }) invalid = false;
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
  private positionListenersAttached = false;
  private readonly host = inject(ElementRef<HTMLElement>);
  protected readonly validationState = new FieldValidationState(
    inject(Injector),
    this.host,
    inject(FormValidationService),
  );
  private readonly repositionDropdown = (): void => this.updateDropdownPosition();
  private onChange: (value: unknown) => void = () => {};
  private onTouched: () => void = () => {};

  @ViewChild('trigger') private triggerButton?: ElementRef<HTMLButtonElement>;
  @ViewChild('dropdownPanel') private dropdownPanel?: ElementRef<HTMLElement>;
  @ViewChild('searchInput') private searchInput?: ElementRef<HTMLInputElement>;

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
      this.closeDropdown();
    }
  }

  ngOnDestroy(): void {
    this.closeDropdown();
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
    this.closeDropdown();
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
    setTimeout(() => {
      if (!this.isOpen) return;
      const panel = this.dropdownPanel?.nativeElement;
      if (!panel) return;
      if (!panel.matches(':popover-open')) panel.showPopover();
      this.updateDropdownPosition();
      if (!this.isOpen) return;
      this.attachPositionListeners();
      if (this.showSearch) this.searchInput?.nativeElement.focus();
    });
  }

  private closeDropdown(restoreFocus = false): void {
    this.isOpen = false;
    this.removePositionListeners();
    const panel = this.dropdownPanel?.nativeElement;
    if (panel?.matches(':popover-open')) panel.hidePopover();
    if (restoreFocus) {
      this.triggerButton?.nativeElement.focus();
    }
  }

  private updateDropdownPosition(): void {
    const trigger = this.triggerButton?.nativeElement;
    const panel = this.dropdownPanel?.nativeElement;
    const viewport = this.host.nativeElement.ownerDocument.defaultView;
    if (!this.isOpen || !trigger || !panel || !viewport) return;

    const triggerRect = trigger.getBoundingClientRect();
    if (triggerRect.bottom <= 0 || triggerRect.top >= viewport.innerHeight) {
      this.closeDropdown();
      return;
    }

    const viewportPadding = 8;
    const gap = 4;
    const availableAbove = Math.max(0, triggerRect.top - viewportPadding - gap);
    const availableBelow = Math.max(
      0,
      viewport.innerHeight - triggerRect.bottom - viewportPadding - gap,
    );
    const desiredHeight = Math.min(panel.scrollHeight || 300, 300);
    const opensAbove = availableBelow < desiredHeight && availableAbove > availableBelow;
    const availableHeight = opensAbove ? availableAbove : availableBelow;
    const maxHeight = Math.min(desiredHeight, availableHeight);
    const width = Math.min(triggerRect.width, viewport.innerWidth - viewportPadding * 2);
    const left = Math.max(
      viewportPadding,
      Math.min(triggerRect.left, viewport.innerWidth - viewportPadding - width),
    );
    const top = opensAbove
      ? triggerRect.top - gap - maxHeight
      : triggerRect.bottom + gap;

    panel.style.left = `${left}px`;
    panel.style.top = `${top}px`;
    panel.style.width = `${width}px`;
    panel.style.maxHeight = `${maxHeight}px`;
  }

  private attachPositionListeners(): void {
    if (this.positionListenersAttached) return;
    const document = this.host.nativeElement.ownerDocument;
    document.addEventListener('scroll', this.repositionDropdown, true);
    document.defaultView?.addEventListener('resize', this.repositionDropdown);
    this.positionListenersAttached = true;
  }

  private removePositionListeners(): void {
    if (!this.positionListenersAttached) return;
    const document = this.host.nativeElement.ownerDocument;
    document.removeEventListener('scroll', this.repositionDropdown, true);
    document.defaultView?.removeEventListener('resize', this.repositionDropdown);
    this.positionListenersAttached = false;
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
