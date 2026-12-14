import { Component, HostListener, inject } from '@angular/core';
import { AppIconComponent } from '../shared/app-icon.component';
import { ColorKey, ThemeMode, ThemeService } from '../theme/theme.service';

@Component({
  selector: 'app-appearance-dialog',
  imports: [AppIconComponent],
  templateUrl: './appearance-dialog.component.html',
})
export class AppearanceDialogComponent {
  protected readonly theme = inject(ThemeService);

  protected updateColor(key: ColorKey, event: Event): void {
    if (!(event.currentTarget instanceof HTMLInputElement)) return;
    this.theme.updateColor(key, event.currentTarget.value);
  }

  @HostListener('document:keydown.escape')
  protected closeOnEscape(): void {
    if (this.theme.appearanceOpen()) this.theme.closeAppearance();
  }

  protected setMode(mode: ThemeMode): void {
    this.theme.setMode(mode);
  }
}
