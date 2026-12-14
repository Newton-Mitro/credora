import { Component, EventEmitter, inject, Output, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router } from '@angular/router';
import { filter } from 'rxjs';
import { AuthService } from '../auth/auth.service';
import { SidebarAccessService } from './sidebar-access.service';
import { isSidebarRouteActive, SidebarRouteItem } from './sidebar-route';
import { SidebarNavLinkComponent } from './sidebar-nav-link.component';

@Component({
  selector: 'app-sidebar-navigation',
  imports: [SidebarNavLinkComponent],
  templateUrl: './sidebar-navigation.component.html',
  host: {
    class: 'flex min-h-0 flex-1',
  },
})
export class SidebarNavigationComponent {
  private readonly router = inject(Router);
  protected readonly auth = inject(AuthService);
  protected readonly access = inject(SidebarAccessService);
  protected readonly activePath = signal(this.normalizePath(this.router.url));

  @Output() readonly closeMenu = new EventEmitter<void>();

  constructor() {
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe((event) => this.activePath.set(this.normalizePath(event.urlAfterRedirects)));
  }

  protected active(item: SidebarRouteItem): boolean {
    return isSidebarRouteActive(item, this.activePath());
  }

  protected close(): void {
    this.closeMenu.emit();
  }

  private normalizePath(url: string): string {
    return url.split(/[?#]/, 1)[0].replace(/\/+$/, '') || '/';
  }
}
