import { DOCUMENT } from '@angular/common';
import { Component, HostListener, computed, inject, signal } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { filter } from 'rxjs';
import { AppIconComponent, AppIconName } from '../shared/app-icon.component';
import { SelectFieldComponent } from '../shared/forms/select-field.component';
import { AuthService } from '../auth/auth.service';
import { ThemeService } from '../theme/theme.service';
import { resolvePageMeta } from './page-meta';
import { SidebarNavigationComponent } from './sidebar-navigation.component';

@Component({
  selector: 'app-admin-layout',
  imports: [FormsModule, AppIconComponent, RouterLink, SelectFieldComponent, SidebarNavigationComponent],
  templateUrl: './admin-layout.component.html',
})
export class AdminLayoutComponent {
  private readonly document = inject(DOCUMENT);
  private readonly router = inject(Router);
  protected readonly theme = inject(ThemeService);
  protected readonly auth = inject(AuthService);
  protected readonly title = 'Credora';
  protected readonly pageTitle = signal('Dashboard');
  protected readonly pageIcon = signal<AppIconName>('house');
  protected readonly mobileMenuOpen = signal(false);
  protected readonly mobileMenuClosing = signal(false);
  protected readonly profileMenuOpen = signal(false);
  private sidebarCloseTimeout: number | undefined;
  protected readonly userInitials = computed(() => {
    const name = this.auth.currentUser()?.displayName.trim() ?? '';
    return name.split(/\s+/).filter(Boolean).slice(0, 2).map((part) => part[0]).join('').toUpperCase() || 'U';
  });
  protected readonly activeRoleName = computed(() => {
    const activeId = this.auth.activeOrganizationId();
    const roleCode = this.auth.currentUser()?.organizations.find((organization) => organization.id === activeId)?.roleCode;
    return roleCode?.replaceAll('_', ' ') ?? (this.auth.currentUser()?.isPlatformAdministrator ? 'Platform administrator' : 'Staff member');
  });
  protected readonly activeOrganizationName = computed(() => {
    const activeId = this.auth.activeOrganizationId();
    return this.auth.currentUser()?.organizations.find((organization) => organization.id === activeId)?.name
      ?? 'Platform workspace';
  });
  protected readonly activeBranchLabel = computed(() => {
    const activeId = this.auth.activeOrganizationId();
    const organization = this.auth.currentUser()?.organizations.find((item) => item.id === activeId);
    if (!organization?.branchId) return 'No branch assigned';
    const branchName = organization.branchName?.trim();
    const branchCode = organization.branchCode?.trim();
    if (branchName && branchCode) return `${branchName} (${branchCode})`;
    return branchName ?? branchCode ?? 'Assigned branch';
  });
  protected readonly organizationOptions = computed(() =>
    (this.auth.currentUser()?.organizations ?? []).map((organization) => ({
      value: organization.id,
      label: organization.name,
    })),
  );

  constructor() {
    this.updatePageTitle(this.router.url);
    this.router.events
      .pipe(
        filter((event): event is NavigationEnd => event instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe((event) => this.updatePageTitle(event.urlAfterRedirects));
  }

  protected openMobileMenu(): void {
    this.cancelSidebarCloseTimeout();
    this.mobileMenuClosing.set(false);
    this.mobileMenuOpen.set(true);
    queueMicrotask(() => this.document.querySelector<HTMLElement>('#admin-sidebar a')?.focus());
  }

  protected closeMobileMenu(): void {
    if (!this.mobileMenuOpen()) return;
    this.mobileMenuClosing.set(true);
    this.mobileMenuOpen.set(false);
    this.cancelSidebarCloseTimeout();
    this.sidebarCloseTimeout = this.document.defaultView?.setTimeout(() => this.finishMobileMenuClose(), 350);
    queueMicrotask(() => this.document.getElementById('mobile-menu-trigger')?.focus());
  }

  protected finishMobileMenuClose(event?: TransitionEvent): void {
    if (
      !this.mobileMenuClosing() ||
      (event &&
        (
          event.target !== event.currentTarget ||
          !['transform', 'translate'].includes(event.propertyName)
        ))
    ) {
      return;
    }

    this.mobileMenuClosing.set(false);
    this.cancelSidebarCloseTimeout();
  }

  private cancelSidebarCloseTimeout(): void {
    if (this.sidebarCloseTimeout === undefined) return;
    this.document.defaultView?.clearTimeout(this.sidebarCloseTimeout);
    this.sidebarCloseTimeout = undefined;
  }

  protected changeOrganization(organizationId: string): void {
    if (organizationId) this.auth.selectOrganization(organizationId);
  }

  protected toggleProfileMenu(event: MouseEvent): void {
    event.stopPropagation();
    this.profileMenuOpen.update((open) => !open);
  }

  protected closeProfileMenu(): void {
    this.profileMenuOpen.set(false);
  }

  protected signOutFromMenu(): void {
    this.closeProfileMenu();
    this.signOut();
  }

  protected signOut(): void {
    this.auth.logout().subscribe({
      next: () => void this.router.navigateByUrl('/login'),
      error: () => void this.router.navigateByUrl('/login'),
    });
  }

  private updatePageTitle(url: string): void {
    const route = url.split(/[?#]/, 1)[0].replace(/\/+$/, '') || '/';
    const meta = resolvePageMeta(
      route,
      this.auth.currentUser()?.isPlatformAdministrator ?? false,
    );
    this.pageTitle.set(meta.title);
    this.pageIcon.set(meta.icon);
  }

  @HostListener('document:keydown.escape')
  protected closeOnEscape(): void {
    this.closeProfileMenu();
    if (this.mobileMenuOpen()) this.closeMobileMenu();
  }

  @HostListener('document:click')
  protected closeProfileMenuOnOutsideClick(): void {
    this.closeProfileMenu();
  }

  @HostListener('window:resize')
  protected closeWhenDesktop(): void {
    if ((this.document.defaultView?.innerWidth ?? 0) > 900) {
      this.mobileMenuOpen.set(false);
      this.mobileMenuClosing.set(false);
      this.cancelSidebarCloseTimeout();
    }
  }
}
