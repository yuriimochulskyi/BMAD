import { Component, OnInit, OnDestroy, ViewChild, ChangeDetectionStrategy, ChangeDetectorRef } from '@angular/core';
import { CommonModule } from '@angular/common';
import { Subscription } from 'rxjs';
import { HubConnectionState } from '@microsoft/signalr';

import { EventFormComponent } from './components/event-form/event-form.component';
import { FilterBarComponent } from './components/filter-bar/filter-bar.component';
import { EventsTableComponent } from './components/events-table/events-table.component';
import { ToastComponent } from './components/toast/toast.component';

import { EventService } from './services/event.service';
import { SignalRService } from './services/signalr.service';
import { NotificationService } from './services/notification.service';

import { Event, CreateEventRequest } from './models/event.model';
import { EventFilter } from './models/event-filter.model';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [
    CommonModule,
    EventFormComponent,
    FilterBarComponent,
    EventsTableComponent,
    ToastComponent
  ],
  templateUrl: './app.component.html',
  styleUrl: './app.component.css',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class AppComponent implements OnInit, OnDestroy {
  @ViewChild(EventFormComponent) eventFormComponent!: EventFormComponent;

  events: Event[] = [];
  isLoading = false;
  total = 0;
  page = 1;
  pageSize = 10;
  totalPages = 0;

  currentFilter: EventFilter = {
    page: 1,
    pageSize: 10,
    sortBy: 'createdAt',
    sortDirection: 'desc'
  };

  connectionState: HubConnectionState = HubConnectionState.Disconnected;
  private subscriptions = new Subscription();

  constructor(
    private eventService: EventService,
    private signalRService: SignalRService,
    private notificationService: NotificationService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    // Load initial events
    this.loadEvents();

    // Connect to SignalR
    this.signalRService.connect();

    // Subscribe to SignalR connection state
    this.subscriptions.add(
      this.signalRService.getConnectionState().subscribe(state => {
        this.connectionState = state;
        this.cdr.markForCheck();
      })
    );

    // Subscribe to real-time events
    this.subscriptions.add(
      this.signalRService.getEvents().subscribe(event => {
        this.onEventReceived(event);
      })
    );
  }

  ngOnDestroy(): void {
    this.subscriptions.unsubscribe();
    this.signalRService.disconnect();
  }

  /**
   * Load events from the API based on current filter.
   */
  loadEvents(): void {
    this.isLoading = true;
    this.cdr.markForCheck();
    
    this.eventService.getEvents(this.currentFilter).subscribe({
      next: (response) => {
        this.events = response.data;
        this.total = response.total;
        this.page = response.page;
        this.pageSize = response.pageSize;
        this.totalPages = response.totalPages;
        this.isLoading = false;
        this.cdr.markForCheck();
      },
      error: (error) => {
        console.error('Failed to load events', error);
        this.isLoading = false;
        this.cdr.markForCheck();
      }
    });
  }

  /**
   * Handle event submission from the form.
   */
  onSubmitEvent(request: CreateEventRequest): void {
    this.eventService.submitEvent(request).subscribe({
      next: (response) => {
        this.eventFormComponent.onSubmitSuccess(response.correlationId);
      },
      error: (error) => {
        const message = error.error?.error || 'Failed to submit event. Please try again.';
        this.eventFormComponent.onSubmitError(message);
      }
    });
  }

  /**
   * Handle real-time event received via SignalR.
   */
  onEventReceived(event: Event): void {
    // Add new event to the top of the list if we're on the first page
    // and no specific filters are applied
    if (this.page === 1 && !this.hasActiveFilters()) {
      this.events = [event, ...this.events.slice(0, this.pageSize - 1)];
      this.total++;
      this.notificationService.info(`New event received: ${event.type}`);
      this.cdr.markForCheck();
    }
  }

  /**
   * Handle filter changes.
   */
  onFilterChange(filter: EventFilter): void {
    this.currentFilter = filter;
    this.loadEvents();
  }

  /**
   * Clear all filters.
   */
  onClearFilters(): void {
    this.currentFilter = {
      page: 1,
      pageSize: this.pageSize,
      sortBy: 'createdAt',
      sortDirection: 'desc'
    };
    this.loadEvents();
  }

  /**
   * Handle page change.
   */
  onPageChange(page: number): void {
    this.currentFilter.page = page;
    this.loadEvents();
  }

  /**
   * Handle page size change.
   */
  onPageSizeChange(pageSize: number): void {
    this.currentFilter.pageSize = pageSize;
    this.currentFilter.page = 1; // Reset to first page
    this.pageSize = pageSize;
    this.loadEvents();
  }

  /**
   * Handle sort change.
   */
  onSortChange(sort: { sortBy: string; sortDirection: 'asc' | 'desc' }): void {
    this.currentFilter.sortBy = sort.sortBy;
    this.currentFilter.sortDirection = sort.sortDirection;
    this.currentFilter.page = 1; // Reset to first page
    this.loadEvents();
  }

  /**
   * Check if any filters are active.
   */
  hasActiveFilters(): boolean {
    return !!(
      this.currentFilter.userId ||
      this.currentFilter.type ||
      this.currentFilter.dateFrom ||
      this.currentFilter.dateTo
    );
  }

  /**
   * Get connection status text.
   */
  getConnectionStatus(): string {
    switch (this.connectionState) {
      case HubConnectionState.Connected:
        return 'Connected';
      case HubConnectionState.Connecting:
        return 'Connecting...';
      case HubConnectionState.Reconnecting:
        return 'Reconnecting...';
      default:
        return 'Disconnected';
    }
  }

  /**
   * Get connection status CSS class.
   */
  getConnectionClass(): string {
    switch (this.connectionState) {
      case HubConnectionState.Connected:
        return 'status-connected';
      case HubConnectionState.Connecting:
      case HubConnectionState.Reconnecting:
        return 'status-connecting';
      default:
        return 'status-disconnected';
    }
  }
}
