# Event Hub Frontend

Angular 18 SPA for real-time event visualization.

## Features

- ✅ Reactive Forms for event submission
- ✅ Real-time updates via SignalR
- ✅ Filtering by Type, UserId, Date range
- ✅ Pagination
- ✅ Connection status indicator
- ✅ Success/error toast messages

## Quick Start

```bash
npm install
npm start
```

Open http://localhost:4200

## Project Structure

```
src/app/
├── components/
│   ├── event-form/       # Event submission form (Reactive Forms)
│   ├── events-table/     # Events display with pagination
│   └── filter-bar/       # Filter controls
├── services/
│   ├── event.service.ts  # HTTP API calls
│   └── signalr.service.ts # Real-time connection
├── models/
│   ├── event.model.ts    # Event interfaces
│   └── event-filter.model.ts
└── app.component.ts      # Main app shell
```

## Components

### EventFormComponent
- Reactive Forms with validation
- Event type dropdown (PageView, Click, Purchase)
- Success/error toast messages

### EventsTableComponent
- Displays events in table format
- Pagination controls
- Loading state

### FilterBarComponent
- Type filter dropdown
- UserId search
- Date range picker
- Clear filters button

## Services

### EventService
```typescript
// Submit new event
submitEvent(request: CreateEventRequest): Observable<CreateEventResponse>

// Get events with filters
getEvents(filter: EventFilter): Observable<EventsListResponse>
```

### SignalRService
```typescript
// Connect to hub
connect(): void

// Subscribe to new events
getEvents(): Observable<Event>

// Get connection state
getConnectionState(): Observable<HubConnectionState>
```

## Configuration

API URL configured in `event.service.ts`:
```typescript
private apiUrl = 'http://localhost:5000/api';
```

SignalR Hub URL in `signalr.service.ts`:
```typescript
private hubUrl = 'http://localhost:5000/event-hub';
```

## Build

```bash
# Development
npm start

# Production build
npm run build
```

## Requirements

- Node.js 18+
- Angular CLI 18
- Backend API running on localhost:5000

Open http://localhost:4200 in your browser.

## API Integration

The frontend connects to:
- **REST API**: `http://localhost:5000/api/events` - For event submission and retrieval
- **SignalR Hub**: `http://localhost:5000/event-hub` - For real-time updates

## Build

```bash
npx ng build
```

Build output will be in the `dist/frontend` directory.
