import { DOCUMENT } from '@angular/common';
import { AfterViewInit, Component, Inject, OnDestroy } from '@angular/core';
import { RouterOutlet } from '@angular/router';

const TABLE_CLASSES = [
  'w-full',
  'min-w-0',
  'max-w-full',
  'table-fixed',
  'max-[1100px]:block',
  'max-[1100px]:border-separate',
];

const TABLE_BODY_CLASSES = ['max-[1100px]:grid', 'max-[1100px]:gap-3'];
const TABLE_ROW_CLASSES = [
  'max-[1100px]:grid',
  'max-[1100px]:rounded-xl',
  'max-[1100px]:border',
  'max-[1100px]:border-border',
  'max-[1100px]:bg-surface',
  'max-[1100px]:px-3',
  'max-[1100px]:py-1',
];
const TABLE_CELL_CLASSES = [
  'min-w-0',
  'max-w-full',
  'break-words',
  'whitespace-normal',
  'max-[1100px]:grid',
  'max-[1100px]:items-start',
  'max-[1100px]:gap-2',
  'max-[1100px]:border-b',
  'max-[1100px]:border-border',
  'max-[1100px]:py-2.5',
  'max-[1100px]:text-left',
];
const TABLE_LABEL_CLASSES = [
  'max-[1100px]:grid-cols-[minmax(6.5rem,38%)_minmax(0,1fr)]',
  'max-[1100px]:before:block',
  'max-[1100px]:before:content-[attr(data-label)]',
  'max-[1100px]:before:text-muted',
  'max-[1100px]:before:text-[11px]',
  'max-[1100px]:before:font-semibold',
  'max-[1100px]:before:break-words',
];

@Component({
  imports: [RouterOutlet],
  selector: 'app-root',
  template: '<router-outlet />',
})
export class App implements AfterViewInit, OnDestroy {
  private tableObserver?: MutationObserver;

  constructor(@Inject(DOCUMENT) private readonly document: Document) {}

  ngAfterViewInit(): void {
    this.document.querySelectorAll<HTMLTableElement>('.table-responsive table').forEach((table) => this.labelTableCells(table));

    const MutationObserverConstructor = this.document.defaultView?.MutationObserver;
    if (!MutationObserverConstructor || !this.document.body) {
      return;
    }

    this.tableObserver = new MutationObserverConstructor((records) => {
      const tables = new Set<HTMLTableElement>();
      for (const record of records) {
        const target = record.target instanceof Element ? record.target : record.target.parentElement;
        const containingTable = target?.closest<HTMLTableElement>('.table-responsive table');
        if (containingTable) {
          tables.add(containingTable);
        }

        for (const node of record.addedNodes) {
          if (!(node instanceof Element)) {
            continue;
          }
          if (node.matches('.table-responsive table')) {
            tables.add(node as HTMLTableElement);
          }
          node.querySelectorAll<HTMLTableElement>('.table-responsive table').forEach((table) => tables.add(table));
        }
      }

      tables.forEach((table) => this.labelTableCells(table));
    });
    this.tableObserver.observe(this.document.body, { childList: true, characterData: true, subtree: true });
  }

  ngOnDestroy(): void {
    this.tableObserver?.disconnect();
  }

  private labelTableCells(table: HTMLTableElement): void {
    table.classList.add(...TABLE_CLASSES);
    table.tHead?.classList.add('max-[1100px]:sr-only');
    for (const body of Array.from(table.tBodies)) {
      body.classList.add(...TABLE_BODY_CLASSES);
    }

    const headerRows = table.tHead?.rows;
    const headerRow = headerRows?.item(Math.max(0, headerRows.length - 1));
    const headers = Array.from(headerRow?.cells ?? [], (cell) => cell.textContent?.replace(/\s+/g, ' ').trim() ?? '');

    table.setAttribute('role', 'table');
    for (const section of [table.tHead, ...Array.from(table.tBodies), table.tFoot]) {
      section?.setAttribute('role', 'rowgroup');
      if (!section) {
        continue;
      }
      for (const row of Array.from(section.rows)) {
        const isHeaderSection = section === table.tHead;
        row.setAttribute('role', 'row');
        if (!isHeaderSection) {
          row.classList.add(...TABLE_ROW_CLASSES);
        }
        let columnIndex = 0;
        const cells = Array.from(row.cells);
        for (const [cellIndex, cell] of cells.entries()) {
          const isHeader = cell.tagName === 'TH';
          const isColumnHeader = isHeader && cell.closest('thead') !== null;
          cell.setAttribute('role', isColumnHeader ? 'columnheader' : isHeader ? 'rowheader' : 'cell');

          if (isHeaderSection) {
            columnIndex += cell.colSpan;
            continue;
          }

          cell.classList.add(...TABLE_CELL_CLASSES);
          if (cell.colSpan > 1) {
            cell.classList.add('max-[1100px]:block', 'max-[1100px]:col-span-full', 'max-[1100px]:border-b-0');
            cell.removeAttribute('data-label');
          } else if (isHeader) {
            cell.classList.add('max-[1100px]:grid-cols-1', 'max-[1100px]:border-b-0');
            cell.removeAttribute('data-label');
          } else {
            const label = headers[columnIndex];
            if (cell.hasAttribute('data-no-mobile-label')) {
              cell.removeAttribute('data-label');
              cell.classList.remove(...TABLE_LABEL_CLASSES);
              cell.classList.add('max-[1100px]:grid-cols-1');
              for (const child of Array.from(cell.children)) {
                child.classList.remove('max-[1100px]:col-start-2');
              }
            } else if (label) {
              cell.setAttribute('data-label', label);
              cell.classList.add(...TABLE_LABEL_CLASSES);
              for (const child of Array.from(cell.children)) {
                child.classList.add('max-[1100px]:col-start-2');
              }
            } else {
              cell.removeAttribute('data-label');
              cell.classList.add('max-[1100px]:grid-cols-1');
            }
          }

          for (const child of Array.from(cell.children)) {
            child.classList.add('min-w-0', 'max-w-full');
          }
          if (cellIndex === cells.length - 1) {
            cell.classList.add('max-[1100px]:border-b-0');
          }
          columnIndex += cell.colSpan;
        }
      }
    }
  }
}
