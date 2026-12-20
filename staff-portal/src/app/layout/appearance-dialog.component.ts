import { Component, HostListener, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { AppIconComponent } from '../shared/app-icon.component';
import { TextFieldComponent } from '../shared/forms/text-field.component';
import { ColorKey, ThemeMode, ThemeService } from '../theme/theme.service';

@Component({
  selector: 'app-appearance-dialog',
  imports: [AppIconComponent, FormsModule, TextFieldComponent],
  templateUrl: './appearance-dialog.component.html',
})
export class AppearanceDialogComponent {
  protected readonly theme = inject(ThemeService);

  protected updateColor(key: ColorKey, value: string): void {
    this.theme.updateColor(key, value);
  }

  @HostListener('document:keydown.escape')
  protected closeOnEscape(): void {
    if (this.theme.appearanceOpen()) this.theme.closeAppearance();
  }

  protected setMode(mode: ThemeMode): void {
    this.theme.setMode(mode);
  }
}
