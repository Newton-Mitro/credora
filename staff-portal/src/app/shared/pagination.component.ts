import { Component, EventEmitter, Input, Output } from '@angular/core';

@Component({
  selector: 'app-pagination',
  templateUrl: './pagination.component.html',
})
export class PaginationComponent {
  @Input() page = 1;
  @Input() pageSize = 25;
  @Input() totalCount = 0;
  @Output() pageChange = new EventEmitter<number>();

  protected get totalPages(): number {
    return Math.max(1, Math.ceil(this.totalCount / this.pageSize));
  }

  protected get firstItem(): number {
    return this.totalCount === 0 ? 0 : (this.page - 1) * this.pageSize + 1;
  }

  protected get lastItem(): number {
    return Math.min(this.page * this.pageSize, this.totalCount);
  }

  protected previous(): void {
    if (this.page > 1) this.pageChange.emit(this.page - 1);
  }

  protected next(): void {
    if (this.page < this.totalPages) this.pageChange.emit(this.page + 1);
  }
}
