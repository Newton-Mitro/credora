import { Component } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { AdminLayoutComponent } from './layout/admin-layout.component';
import { AppearanceDialogComponent } from './appearance/appearance-dialog.component';

@Component({
  selector: 'app-admin-shell',
  imports: [AdminLayoutComponent, RouterOutlet, AppearanceDialogComponent],
  template: `
    <app-admin-layout>
      <router-outlet />
    </app-admin-layout>
    <app-appearance-dialog />
  `,
})
export class AdminShellComponent {}
