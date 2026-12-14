import { DOCUMENT } from '@angular/common';
import { AfterViewInit, Component, inject, OnDestroy } from '@angular/core';
import { RouterOutlet } from '@angular/router';
import { ResponsiveTableService } from './responsive-table.service';

@Component({
  imports: [RouterOutlet],
  selector: 'app-root',
  template: '<router-outlet />',
})
export class App implements AfterViewInit, OnDestroy {
  private readonly document = inject(DOCUMENT);
  private readonly responsiveTables = inject(ResponsiveTableService);

  ngAfterViewInit(): void {
    this.responsiveTables.initialize(this.document);
  }

  ngOnDestroy(): void {
    this.responsiveTables.destroy();
  }
}
