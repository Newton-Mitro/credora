import { Component, Input } from '@angular/core';
import { IdentifierDisplayComponent } from './identifier-display.component';

interface IdentifierTextPart {
  text: string;
  isIdentifier: boolean;
}

@Component({
  selector: 'app-identifier-text',
  standalone: true,
  imports: [IdentifierDisplayComponent],
  templateUrl: './identifier-text.component.html',
  host: { class: 'inline' },
})
export class IdentifierTextComponent {
  @Input({ required: true }) text = '';
  @Input() label = 'identifier in description';

  protected get parts(): IdentifierTextPart[] {
    const parts: IdentifierTextPart[] = [];
    const identifierPattern = /\b[A-Z]{2,6}-[0-9A-F]{32}\b/gi;
    let lastIndex = 0;

    for (const match of this.text.matchAll(identifierPattern)) {
      const index = match.index;
      if (index > lastIndex) {
        parts.push({ text: this.text.slice(lastIndex, index), isIdentifier: false });
      }
      parts.push({ text: match[0], isIdentifier: true });
      lastIndex = index + match[0].length;
    }

    if (lastIndex < this.text.length || parts.length === 0) {
      parts.push({ text: this.text.slice(lastIndex), isIdentifier: false });
    }

    return parts;
  }
}
