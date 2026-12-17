import { CommonModule } from '@angular/common';
import { Component, Input } from '@angular/core';

export interface PolicyHistoryEntry {
  id: string;
  effectiveFrom: string;
  effectiveTo: string | null;
  createdAt: string;
  createdById: string | null;
  summary: string;
}

@Component({
  selector: 'app-policy-history',
  imports: [CommonModule],
  template: `
    <section class="mb-5 rounded-2xl border border-border bg-surface p-5 shadow-sm" aria-labelledby="policy-history-title">
      <div class="mb-4">
        <h2 id="policy-history-title" class="m-0 text-base font-semibold">Policy history</h2>
        <p class="mb-0 mt-1 text-xs text-muted">Each entry preserves the product terms for its effective period.</p>
      </div>
      @if (entries.length) {
        <ol
          class="m-0 grid list-none gap-3 p-0"
          [ngClass]="scrollItems ? 'xl:h-[min(24rem,calc(100vh-10rem))] xl:overflow-y-auto xl:overscroll-contain' : ''"
        >
          @for (entry of entries; track entry.id) {
            <li class="rounded-xl border border-border bg-background/50 p-4">
              <div class="flex flex-wrap items-center justify-between gap-2">
                <span class="rounded-full bg-primary/10 px-2.5 py-1 text-xs font-semibold text-primary">{{ status(entry) }}</span>
                <p class="m-0 text-xs text-muted">Effective {{ entry.effectiveFrom | date:'medium' }}</p>
              </div>
              @if (entry.effectiveTo) {
                <p class="mb-0 mt-1 text-xs text-muted">Through {{ entry.effectiveTo | date:'medium' }}</p>
              }
              <p class="mb-0 mt-3 text-sm text-foreground">{{ entry.summary }}</p>
              <p class="mb-0 mt-2 text-xs text-muted">
                Recorded {{ entry.createdAt | date:'medium' }} ·
                {{ entry.createdById ? 'User ' + entry.createdById : 'System baseline' }}
              </p>
            </li>
          }
        </ol>
      } @else {
        <p class="m-0 text-sm text-muted">No policy history is available for this product.</p>
      }
    </section>
  `,
})
export class PolicyHistoryComponent {
  @Input() entries: readonly PolicyHistoryEntry[] = [];
  @Input() scrollItems = false;

  protected status(entry: PolicyHistoryEntry): string {
    const now = Date.now();
    if (new Date(entry.effectiveFrom).getTime() > now) return 'Scheduled';
    if (entry.effectiveTo && new Date(entry.effectiveTo).getTime() <= now) return 'Historical';
    return 'Effective';
  }
}
