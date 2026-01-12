# Event Hub Backend

ASP.NET Core 8 Web API with Azure Functions for event processing.

## Projects

| Project | Description |
|---------|-------------|
| EventHub.API | REST API, SignalR Hub, Service Bus publisher |
| EventHub.Core | Domain models, enums, interfaces |
| EventHub.Data | EF Core DbContext, repositories |
| EventHub.Functions | Azure Functions for event processing |

## Quick Start

```bash
cd EventHub.API
dotnet run --urls "http://localhost:5000"
```

## Configuration

### appsettings.Development.json

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=EventHubDb;Trusted_Connection=true;TrustServerCertificate=true",
    "ServiceBus": ""
  },
  "Logging": {
    "LogLevel": {
      "Default": "Information"
    }
  }
}
```

### Local Development (No Azure)

When `ServiceBus` is empty, the API uses `MockServiceBusPublisher`:
- Events saved directly to database
- SignalR broadcasts immediately
- Full functionality without Azure

### With Azure Service Bus

Set connection string to enable real Service Bus:
```json
{
  "ConnectionStrings": {
    "ServiceBus": "Endpoint=sb://your-namespace.servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=..."
  }
}
```

## API Endpoints

| Method | Endpoint | Description |
|--------|----------|-------------|
| POST | /api/events | Create new event (returns 202) |
| GET | /api/events | List events with filtering |
| GET | /health | Health check |

### SignalR Hub

- **Endpoint:** /event-hub
- **Method:** EventCreated (broadcasts new events)

## Database

Uses SQL Server LocalDB by default. Database created automatically on first run.

### Manual Migration

```bash
cd EventHub.Data
dotnet ef migrations add <Name> --startup-project ../EventHub.API
dotnet ef database update --startup-project ../EventHub.API
```

## Project Dependencies

```
EventHub.API
  └── EventHub.Core
  └── EventHub.Data
        └── EventHub.Core

EventHub.Functions
  └── EventHub.Core
  └── EventHub.Data
```

## Testing

```powershell
# Health check
Invoke-RestMethod -Uri "http://localhost:5000/health" -Method Get

# Create event
Invoke-RestMethod -Uri "http://localhost:5000/api/events" -Method Post `
  -ContentType "application/json" `
  -Body '{"userId":"test","type":"Click","description":"Test"}'

# Get events
Invoke-RestMethod -Uri "http://localhost:5000/api/events" -Method Get
```

## API Endpoints

### POST /api/events
Submit a new event. Returns 202 Accepted immediately.

**Request:**
```json
{
  "userId": "user123",
  "type": "Click",
  "description": "Clicked checkout button"
}
```

**Response (202):**
```json
{
  "correlationId": "12345-67890-abcde"
}
```

### GET /api/events
Get events with optional filtering and pagination.

**Query Parameters:**
- `userId` (optional): Filter by user ID
- `type` (optional): Filter by event type (PageView, Click, Purchase)
- `dateFrom` (optional): Filter by start date
- `dateTo` (optional): Filter by end date
- `page` (optional, default: 1): Page number
- `pageSize` (optional, default: 50, max: 500): Items per page

**Response:**
```json
{
  "data": [
    {
      "id": "guid",
      "userId": "user123",
      "type": "Click",
      "description": "Clicked checkout button",
      "createdAt": "2026-01-12T10:00:00Z"
    }
  ],
  "total": 100,
  "page": 1,
  "pageSize": 50,
  "totalPages": 2
}
```

### GET /api/events/{id}
Get a single event by ID.

### GET /health
Health check endpoint.

## SignalR Hub

Connect to `/event-hub` for real-time event updates.

**Client Methods:**
- `ReceiveEvent(event)`: Called when a new event is processed

## Configuration

### appsettings.json

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Your SQL Server connection string",
    "ServiceBus": "Your Azure Service Bus connection string (optional)"
  }
}
```

### Development Mode

In development, if no Service Bus connection string is provided, the API uses a mock publisher that logs messages instead of sending them to a queue.

## Architecture

1. **API Layer** (EventHub.API)
   - Receives HTTP requests
   - Validates input
   - Publishes to Service Bus (or mock)
   - Returns 202 Accepted immediately

2. **Function Layer** (EventHub.Functions)
   - Triggered by Service Bus messages
   - Persists events to database
   - Broadcasts to SignalR clients

3. **Data Layer** (EventHub.Data)
   - Entity Framework Core
   - Repository pattern
   - SQL Server storage

4. **Core Layer** (EventHub.Core)
   - Domain models
   - Interfaces
   - Enums
