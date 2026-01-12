import { Component, EventEmitter, Input, Output, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { EventFilter } from '../../models/event-filter.model';

@Component({
  selector: 'app-filter-bar',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './filter-bar.component.html',
  styleUrl: './filter-bar.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class FilterBarComponent {
  @Input() currentFilter: EventFilter = {
    page: 1,
    pageSize: 50
  };
  
  @Output() filterChange = new EventEmitter<EventFilter>();
  @Output() clearFilters = new EventEmitter<void>();

  eventTypes = ['', 'PageView', 'Click', 'Purchase'];
  
  userId = '';
  selectedType = '';
  dateFrom = '';
  dateTo = '';

  onFilterChange(): void {
    // datetime-local gives "2026-01-12T08:00" which JS parses as local time
    // toISOString() will correctly convert it to UTC
    const filter: EventFilter = {
      page: 1,
      pageSize: this.currentFilter.pageSize,
      userId: this.userId || undefined,
      type: this.selectedType || undefined,
      dateFrom: this.dateFrom ? new Date(this.dateFrom) : undefined,
      dateTo: this.dateTo ? new Date(this.dateTo) : undefined
    };

    this.filterChange.emit(filter);
  }

  onClearFilters(): void {
    this.userId = '';
    this.selectedType = '';
    this.dateFrom = '';
    this.dateTo = '';
    this.clearFilters.emit();
  }

  hasActiveFilters(): boolean {
    return !!(this.userId || this.selectedType || this.dateFrom || this.dateTo);
  }
}
