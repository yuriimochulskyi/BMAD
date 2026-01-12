import { Component, EventEmitter, Input, Output, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Event, EventsListResponse } from '../../models/event.model';
import { SkeletonComponent } from '../skeleton/skeleton.component';

@Component({
  selector: 'app-events-table',
  standalone: true,
  imports: [CommonModule, SkeletonComponent],
  templateUrl: './events-table.component.html',
  styleUrl: './events-table.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class EventsTableComponent {
  @Input() events: Event[] = [];
  @Input() isLoading = false;
  @Input() total = 0;
  @Input() page = 1;
  @Input() pageSize = 10;
  @Input() totalPages = 0;
  @Input() sortBy = 'createdAt';
  @Input() sortDirection: 'asc' | 'desc' = 'desc';

  @Output() pageChange = new EventEmitter<number>();
  @Output() pageSizeChange = new EventEmitter<number>();
  @Output() sortChange = new EventEmitter<{ sortBy: string; sortDirection: 'asc' | 'desc' }>();

  pageSizeOptions = [10, 25, 50, 100];

  getEventTypeClass(type: string): string {
    switch (type) {
      case 'PageView': return 'type-pageview';
      case 'Click': return 'type-click';
      case 'Purchase': return 'type-purchase';
      default: return '';
    }
  }

  formatDate(date: Date | string): string {
    // Server returns UTC time, ensure proper conversion to local
    let d: Date;
    if (typeof date === 'string') {
      // If no timezone indicator, assume UTC
      const dateStr = date.endsWith('Z') ? date : date + 'Z';
      d = new Date(dateStr);
    } else {
      d = new Date(date);
    }
    return d.toLocaleString();
  }

  onPageChange(newPage: number): void {
    if (newPage >= 1 && newPage <= this.totalPages) {
      this.pageChange.emit(newPage);
    }
  }

  onPageSizeChange(event: globalThis.Event): void {
    const target = event.target as HTMLSelectElement;
    const newSize = parseInt(target.value, 10);
    this.pageSizeChange.emit(newSize);
  }

  onSort(column: string): void {
    let newDirection: 'asc' | 'desc' = 'asc';
    if (this.sortBy === column) {
      // Toggle direction if same column
      newDirection = this.sortDirection === 'asc' ? 'desc' : 'asc';
    } else if (column === 'createdAt') {
      // Default to desc for date
      newDirection = 'desc';
    }
    this.sortChange.emit({ sortBy: column, sortDirection: newDirection });
  }

  getSortIcon(column: string): string {
    if (this.sortBy !== column) return '↕';
    return this.sortDirection === 'asc' ? '↑' : '↓';
  }

  get showPagination(): boolean {
    return this.totalPages > 1;
  }

  get pageNumbers(): number[] {
    const pages: number[] = [];
    const start = Math.max(1, this.page - 2);
    const end = Math.min(this.totalPages, this.page + 2);
    
    for (let i = start; i <= end; i++) {
      pages.push(i);
    }
    
    return pages;
  }
}
