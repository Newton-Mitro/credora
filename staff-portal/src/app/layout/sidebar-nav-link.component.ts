import { Component, Input } from '@angular/core';
import { RouterLink } from '@angular/router';
import { AppIconComponent, AppIconName } from '../shared/app-icon.component';

@Component({
  selector: 'app-sidebar-nav-link',
  imports: [RouterLink, AppIconComponent],
  host: { class: 'block min-w-0' },
  template: `
    <a
      [routerLink]="route"
      [attr.aria-current]="active ? 'page' : null"
      [attr.title]="title || null"
      class="group flex min-h-[2.4rem] min-w-0 items-center gap-2.5 overflow-hidden whitespace-nowrap rounded-xl border border-transparent px-2.5 py-1.5 text-sm font-medium text-sidebar-foreground/70 no-underline transition-[background-color,border-color,color,transform] duration-150 hover:translate-x-px hover:bg-white/[.07] hover:text-sidebar-foreground focus-visible:outline-2 focus-visible:outline-offset-2 focus-visible:outline-secondary aria-[current=page]:border-sidebar-foreground/10 aria-[current=page]:bg-white/[.09] aria-[current=page]:text-sidebar-foreground aria-[current=page]:shadow-sm"
    >
      <span class="grid size-[1.8rem] shrink-0 place-items-center rounded-[.65rem] border border-sidebar-foreground/10 bg-white/5 text-sidebar-foreground/75 transition-colors duration-150 group-hover:border-secondary/30 group-hover:bg-secondary/20 group-hover:text-sidebar-foreground group-aria-[current=page]:border-secondary/30 group-aria-[current=page]:bg-secondary/20 group-aria-[current=page]:text-sidebar-foreground">
        <app-icon [name]="icon" />
      </span>
      <span class="min-w-0 truncate"><ng-content /></span>
    </a>
  `,
})
export class SidebarNavLinkComponent {
  @Input({ required: true }) route = '';
  @Input({ required: true }) icon: AppIconName = 'house';
  @Input() active = false;
  @Input() title = '';
}
