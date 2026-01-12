import { Injectable } from '@angular/core';
import { HttpClient, HttpParams } from '@angular/common/http';
import { Observable } from 'rxjs';
import { Event, EventsListResponse, CreateEventRequest, CreateEventResponse } from '../models/event.model';
import { EventFilter } from '../models/event-filter.model';
import { environment } from '../../environments/environment';

@Injectable({
  providedIn: 'root'
})
export class EventService {
  private readonly apiUrl = `${environment.apiUrl}/events`;

  constructor(private http: HttpClient) {}

  /**
   * Submit a new event to the API.
   * Returns 202 Accepted with a correlation ID.
   */
  submitEvent(request: CreateEventRequest): Observable<CreateEventResponse> {
    return this.http.post<CreateEventResponse>(this.apiUrl, request);
  }

  /**
   * Get events with optional filtering and pagination.
   */
  getEvents(filter: EventFilter): Observable<EventsListResponse> {
    let params = new HttpParams()
      .set('page', filter.page.toString())
      .set('pageSize', filter.pageSize.toString());

    if (filter.userId) {
      params = params.set('userId', filter.userId);
    }

    if (filter.type) {
      params = params.set('type', filter.type);
    }

    if (filter.dateFrom) {
      // Send as local time (matching how CreatedAt is displayed in UI)
      const d = filter.dateFrom;
      const iso = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}T${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}:00`;
      params = params.set('dateFrom', iso);
    }

    if (filter.dateTo) {
      // Send as local time (matching how CreatedAt is displayed in UI)
      const d = filter.dateTo;
      const iso = `${d.getFullYear()}-${String(d.getMonth() + 1).padStart(2, '0')}-${String(d.getDate()).padStart(2, '0')}T${String(d.getHours()).padStart(2, '0')}:${String(d.getMinutes()).padStart(2, '0')}:59`;
      params = params.set('dateTo', iso);
    }

    if (filter.sortBy) {
      params = params.set('sortBy', filter.sortBy);
    }

    if (filter.sortDirection) {
      params = params.set('sortDirection', filter.sortDirection);
    }

    return this.http.get<EventsListResponse>(this.apiUrl, { params });
  }

  /**
   * Get a single event by ID.
   */
  getEventById(id: string): Observable<Event> {
    return this.http.get<Event>(`${this.apiUrl}/${id}`);
  }
}
