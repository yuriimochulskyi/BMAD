# Event Hub - Real-Time Event Collection Platform

A real-time event collection and visualization system built with Angular 18, .NET 8 Web API, and Azure services.

## 🏗️ Architecture Overview

```
┌─────────────────┐     ┌──────────────────┐     ┌─────────────────┐
│   Angular SPA   │────▶│   .NET Web API   │────▶│ Azure Service   │
│  (localhost:4200)│◀────│ (localhost:5000) │     │      Bus        │
└─────────────────┘     └──────────────────┘     └────────┬────────┘
        ▲                        │                        │
        │                        │                        ▼
        │                        │               ┌─────────────────┐
        │                        ▼               │  Azure Function │
        │               ┌──────────────────┐     │ (Service Bus    │
        └───────────────│    SignalR Hub   │◀────│    Trigger)     │
                        └──────────────────┘     └────────┬────────┘
                                                          │
                                                          ▼
                                                 ┌─────────────────┐
                                                 │   Azure SQL /   │
                                                 │    LocalDB      │
                                                 └─────────────────┘
```

### Data Flow

1. **User creates event** in Angular UI
2. **API receives event** → validates → publishes to Service Bus → returns 202 Accepted
3. **Azure Function** triggered by Service Bus → persists to database
4. **SignalR Hub** broadcasts new event to all connected clients
5. **UI updates in real-time** without page refresh

## 📁 Project Structure

```
event-hub/
├── backend/
│   ├── EventHub.API/          # ASP.NET Core 8 Web API
│   │   ├── Controllers/       # REST endpoints
│   │   ├── Hubs/              # SignalR Hub
│   │   ├── Models/            # Request/Response DTOs
│   │   ├── Services/          # Service Bus publisher
│   │   └── Middleware/        # Exception handling
│   │
│   ├── EventHub.Core/         # Domain layer
│   │   ├── Models/            # Event entity
│   │   ├── Enums/             # EventType enum
│   │   └── Interfaces/        # Repository interface
│   │
│   ├── EventHub.Data/         # Data access layer
│   │   ├── DbContext/         # EF Core context
│   │   └── Repositories/      # Repository implementation
│   │
│   └── EventHub.Functions/    # Azure Functions
│       └── EventProcessingFunction.cs
│
├── frontend/                  # Angular 18 SPA
│   └── src/app/
│       ├── components/        # UI components
│       │   ├── event-form/    # Event submission form
│       │   ├── events-table/  # Events display table
│       │   └── filter-bar/    # Filter controls
│       ├── services/          # HTTP & SignalR services
│       └── models/            # TypeScript interfaces
│
└── docs/                      # Documentation
    ├── brief.md
    ├── prd.md
    └── technical-spec.md
```

## 🚀 Quick Start

### Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 18+](https://nodejs.org/)
- [SQL Server LocalDB](https://docs.microsoft.com/en-us/sql/database-engine/configure-windows/sql-server-express-localdb) (included with Visual Studio)

### 1. Clone & Setup

```bash
git clone <repository-url>
cd event-hub
```

### 2. Start Backend API

```bash
cd backend/EventHub.API
dotnet run --urls "http://localhost:5000"
```

The API will:
- Create the database automatically (LocalDB)
- Apply migrations
- Start listening on http://localhost:5000

### 3. Start Frontend

```bash
cd frontend
npm install
npm start
```

Open http://localhost:4200 in your browser.

### 4. Test the Application

1. Fill in the event form (User ID, Type, Description)
2. Click "Submit Event"
3. Watch the event appear in the table in real-time!

## 📡 API Endpoints

### POST /api/events
Submit a new event.

**Request:**
```json
{
  "userId": "user123",
  "type": "Click",
  "description": "Clicked checkout button"
}
```

**Response:** `202 Accepted`
```json
{
  "correlationId": "0HNIHLBO8CBI5:00000001"
}
```

### GET /api/events
Retrieve events with filtering and pagination.

**Query Parameters:**
| Parameter | Type | Description |
|-----------|------|-------------|
| userId | string | Filter by user ID |
| type | string | Filter by event type (PageView, Click, Purchase) |
| dateFrom | DateTime | Filter events after this date |
| dateTo | DateTime | Filter events before this date |
| page | int | Page number (default: 1) |
| pageSize | int | Items per page (default: 50, max: 500) |

**Response:** `200 OK`
```json
{
  "data": [
    {
      "id": "3fa85f64-5717-4562-b3fc-2c963f66afa6",
      "userId": "user123",
      "type": "Click",
      "description": "Clicked checkout button",
      "createdAt": "2026-01-12T10:30:00Z"
    }
  ],
  "total": 1,
  "page": 1,
  "pageSize": 50,
  "totalPages": 1
}
```

### GET /health
Health check endpoint.

**Response:** `200 OK` - "Healthy"

### SignalR Hub: /event-hub
Real-time event notifications.

**Client subscription:**
```typescript
connection.on('EventCreated', (event: Event) => {
  // Handle new event
});
```

## 🔧 Configuration

### Backend (appsettings.json)

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=(localdb)\\MSSQLLocalDB;Database=EventHubDb;Trusted_Connection=true;TrustServerCertificate=true",
    "ServiceBus": ""
  }
}
```

### Local Development Mode

When `ServiceBus` connection string is empty, the API uses `MockServiceBusPublisher` which:
- Saves events directly to the database
- Broadcasts via SignalR immediately
- No Azure Service Bus required for local development

### Production Configuration

Set the following in Azure App Service Configuration:
- `ConnectionStrings__DefaultConnection` - Azure SQL connection string
- `ConnectionStrings__ServiceBus` - Azure Service Bus connection string

## 🧪 Testing

### Unit Tests

```bash
# Run backend unit tests
cd backend
dotnet test

# Expected output: 46 tests passed
```

Test coverage includes:
- **Controllers** - EventsController POST/GET endpoints
- **Repositories** - EventRepository CRUD and filtering
- **Validators** - FluentValidation rules for requests
- **Services** - Service Bus publisher
- **SignalR Hub** - Real-time connection handling
- **Models** - Event entity validation

### Manual API Testing

```powershell
# Submit an event
Invoke-RestMethod -Uri "http://localhost:5000/api/events" -Method Post `
  -ContentType "application/json" `
  -Body '{"userId":"test-user","type":"Click","description":"Test event"}'

# Get all events
Invoke-RestMethod -Uri "http://localhost:5000/api/events" -Method Get

# Get filtered events
Invoke-RestMethod -Uri "http://localhost:5000/api/events?type=Click&userId=test-user" -Method Get

# Health check
Invoke-RestMethod -Uri "http://localhost:5000/health" -Method Get
```

## 🏛️ Key Technologies

| Layer | Technology |
|-------|------------|
| Frontend | Angular 18 (Standalone Components) |
| UI Forms | Angular Reactive Forms |
| Real-time | SignalR (@microsoft/signalr) |
| Backend | ASP.NET Core 8 Web API |
| ORM | Entity Framework Core 8 |
| Database | SQL Server (LocalDB / Azure SQL) |
| Messaging | Azure Service Bus (optional for local) |
| Functions | Azure Functions (.NET 8 Isolated) |

## 📋 Event Model

```typescript
interface Event {
  id: string;           // GUID
  userId: string;       // User identifier
  type: EventType;      // PageView | Click | Purchase
  description: string;  // Event details
  createdAt: Date;      // When event was created
  processedAt?: Date;   // When event was processed (optional)
}
```

## 🔄 Development Workflow

### Adding a New Event Type

1. Update `EventHub.Core/Enums/EventType.cs`
2. Update Angular `event.model.ts`
3. Update form dropdown in `event-form.component.ts`

### Database Migrations

```bash
cd backend/EventHub.Data
dotnet ef migrations add <MigrationName> --startup-project ../EventHub.API
dotnet ef database update --startup-project ../EventHub.API
```

## 📚 Documentation

- [Project Brief](docs/brief.md) - Business context and goals
- [PRD](docs/prd.md) - Detailed requirements
- [Technical Spec](docs/technical-spec.md) - Implementation details
- [Design Decisions](DESIGN-DECISIONS.md) - Architecture trade-offs

## 🛡️ Error Handling

The application implements layered error handling:

- **Frontend:** HTTP interceptor catches errors, displays user-friendly messages
- **Backend:** Global exception middleware returns consistent error responses
- **Function:** Try-catch with structured logging

## 📊 Logging & Monitoring

Structured logging is implemented throughout:

```csharp
_logger.LogInformation("[{CorrelationId}] Event received: UserId={UserId}, Type={Type}",
    correlationId, request.UserId, request.Type);
```

**Application Insights** is integrated for production monitoring:
- Automatic request tracking
- Dependency tracking (SQL, Service Bus)
- Custom metrics and events
- Live metrics stream

## 🚀 CI/CD Pipeline

GitHub Actions workflow in `.github/workflows/ci.yml`:
- Builds and tests backend (.NET)
- Builds frontend (Angular)
- Deploys to Azure on push to main

## 🏗️ Infrastructure as Code

Azure Bicep templates in `infra/`:
- App Service + App Service Plan
- Azure SQL Database
- Service Bus Queue
- Azure Functions
- Application Insights
- Static Web App

Deploy with:
```bash
az deployment group create --resource-group rg-eventhub-dev --template-file infra/main.bicep
```

## � Docker Support

### Run with Docker Compose

```bash
# Build and run
docker-compose up --build

# Access
# API: http://localhost:5000
# Swagger: http://localhost:5000/swagger
```

### Build Docker Image

```bash
docker build -t eventhub-api -f Dockerfile .
```

## 🚧 Future Enhancements

- [ ] Authentication (Azure AD B2C)
- [ ] Event replay/debugging tools
- [ ] Advanced analytics dashboard
- [ ] Frontend unit tests (Jasmine/Karma)

## 📄 License

MIT License - See LICENSE file for details.
