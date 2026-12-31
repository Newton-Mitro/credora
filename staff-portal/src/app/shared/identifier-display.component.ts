import { DOCUMENT } from '@angular/common';
import { Component, inject, Input, signal } from '@angular/core';
import { compactIdentifier } from './identifier-utils';

@Component({
  selector: 'app-identifier-display',
  standalone: true,
  templateUrl: './identifier-display.component.html',
  host: { class: 'inline-flex min-w-0 max-w-full items-center gap-1.5 align-middle' },
})
export class IdentifierDisplayComponent {
  @Input({ required: true }) value = '';
  @Input() label = 'identifier';

  protected readonly copyState = signal<'idle' | 'copied' | 'failed'>('idle');
  private readonly document = inject(DOCUMENT);

  protected get shortValue(): string {
    return compactIdentifier(this.value);
  }

  protected async copy(): Promise<void> {
    this.copyState.set('idle');
    const clipboard = this.document.defaultView?.navigator.clipboard;
    if (!clipboard) {
      this.copyState.set('failed');
      return;
    }

    try {
      await clipboard.writeText(this.value);
      this.copyState.set('copied');
    } catch {
      this.copyState.set('failed');
    }
  }
}
