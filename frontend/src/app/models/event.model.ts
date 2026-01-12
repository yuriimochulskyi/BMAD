export interface Event {
  id: string;
  userId: string;
  type: string;
  description: string;
  createdAt: Date;
}

export interface EventsListResponse {
  data: Event[];
  total: number;
  page: number;
  pageSize: number;
  totalPages: number;
}

export interface CreateEventRequest {
  userId: string;
  type: string;
  description: string;
}

export interface CreateEventResponse {
  correlationId: string;
}
