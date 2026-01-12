# Event Hub Technical Specification
**For Quick Implementation**

---

## 1. Project Structure

```
event-hub/
├── backend/
│   ├── EventHub.API/                    # ASP.NET Core 8 Web API
│   │   ├── Controllers/
│   │   │   └── EventsController.cs
│   │   ├── Models/
│   │   │   ├── CreateEventRequest.cs
│   │   │   ├── EventResponse.cs
│   │   │   └── EventsListResponse.cs
│   │   ├── Services/
│   │   │   └── ServiceBusPublisher.cs
│   │   ├── Middleware/
│   │   │   └── ExceptionHandlingMiddleware.cs
│   │   ├── Program.cs
│   │   ├── appsettings.json
│   │   └── EventHub.API.csproj
│   │
│   ├── EventHub.Core/
│   │   ├── Models/
│   │   │   └── Event.cs
│   │   ├── Enums/
│   │   │   └── EventType.cs
│   │   └── Interfaces/
│   │       └── IEventRepository.cs
│   │
│   ├── EventHub.Data/
│   │   ├── DbContext/
│   │   │   └── EventHubDbContext.cs
│   │   ├── Repositories/
│   │   │   └── EventRepository.cs
│   │   └── Migrations/
│   │       └── InitialCreate.cs
│   │
│   └── EventHub.Functions/
│       ├── EventProcessingFunction.cs
│       ├── host.json
│       ├── local.settings.json
│       └── EventHub.Functions.csproj
│
├── frontend/
│   ├── src/
│   │   ├── app/
│   │   │   ├── components/
│   │   │   │   ├── event-form/
│   │   │   │   │   └── event-form.component.ts
│   │   │   │   ├── events-table/
│   │   │   │   │   └── events-table.component.ts
│   │   │   │   ├── filter-bar/
│   │   │   │   │   └── filter-bar.component.ts
│   │   │   │   └── app.component.ts
│   │   │   ├── services/
│   │   │   │   ├── event.service.ts
│   │   │   │   └── signalr.service.ts
│   │   │   ├── models/
│   │   │   │   ├── event.ts
│   │   │   │   └── event-filter.ts
│   │   │   └── app.module.ts
│   │   ├── main.ts
│   │   ├── styles.css
│   │   └── index.html
│   ├── angular.json
│   ├── tsconfig.json
│   ├── package.json
│   └── README.md
│
└── docs/
    ├── brief.md
    ├── prd.md
    └── technical-spec.md
```

---

## 2. Database Schema (Azure SQL)

### Event Table

```sql
CREATE TABLE Events (
    Id UNIQUEIDENTIFIER PRIMARY KEY DEFAULT NEWID(),
    UserId NVARCHAR(256) NOT NULL,
    Type INT NOT NULL,  -- 0=PageView, 1=Click, 2=Purchase
    Description NVARCHAR(1024) NOT NULL,
    CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
    ProcessedAt DATETIME2 NULL
);

-- Indexes for queries
CREATE NONCLUSTERED INDEX IDX_UserId ON Events(UserId);
CREATE NONCLUSTERED INDEX IDX_Type ON Events(Type);
CREATE NONCLUSTERED INDEX IDX_CreatedAt ON Events(CreatedAt DESC);
CREATE NONCLUSTERED INDEX IDX_UserId_Type_CreatedAt ON Events(UserId, Type, CreatedAt DESC);
```

### EF Core Model

```csharp
// EventHub.Core/Models/Event.cs
public class Event
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = null!;
    public EventType Type { get; set; }
    public string Description { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
}

// EventHub.Core/Enums/EventType.cs
public enum EventType
{
    PageView = 0,
    Click = 1,
    Purchase = 2
}

// EventHub.Data/DbContext/EventHubDbContext.cs
public class EventHubDbContext : DbContext
{
    public DbSet<Event> Events { get; set; }

    public EventHubDbContext(DbContextOptions<EventHubDbContext> options) 
        : base(options) { }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Event>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.UserId).IsRequired().HasMaxLength(256);
            entity.Property(e => e.Description).IsRequired().HasMaxLength(1024);
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            
            entity.HasIndex(e => e.UserId);
            entity.HasIndex(e => e.Type);
            entity.HasIndex(e => e.CreatedAt);
            entity.HasIndex(e => new { e.UserId, e.Type, e.CreatedAt });
        });
    }
}
```

---

## 3. API Contracts

### POST /api/events - Submit Event

**Request:**
```json
{
    "userId": "user123",
    "type": "Click",
    "description": "Clicked checkout button on homepage"
}
```

**Response (202 Accepted):**
```json
{
    "correlationId": "12345-67890-abcde"
}
```

**Models:**
```csharp
// EventHub.API/Models/CreateEventRequest.cs
public class CreateEventRequest
{
    public string UserId { get; set; } = null!;
    public string Type { get; set; } = null!;  // "PageView", "Click", "Purchase"
    public string Description { get; set; } = null!;
}

// EventHub.API/Models/EventResponse.cs
public class EventResponse
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = null!;
    public string Type { get; set; } = null!;
    public string Description { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}

// EventHub.API/Models/EventsListResponse.cs
public class EventsListResponse
{
    public List<EventResponse> Data { get; set; } = new();
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}
```

### Controller Implementation

```csharp
// EventHub.API/Controllers/EventsController.cs
[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private readonly IServiceBusPublisher _serviceBusPublisher;
    private readonly IEventRepository _repository;
    private readonly ILogger<EventsController> _logger;

    [HttpPost]
    [ProduceResponseType(202)]
    public async Task<IActionResult> CreateEvent(
        [FromBody] CreateEventRequest request)
    {
        var correlationId = HttpContext.TraceIdentifier;
        _logger.LogInformation($"[{correlationId}] Received event: {request.UserId} - {request.Type}");

        // Validate
        if (string.IsNullOrWhiteSpace(request.UserId) ||
            string.IsNullOrWhiteSpace(request.Description) ||
            !Enum.TryParse<EventType>(request.Type, out _))
        {
            return BadRequest("Invalid event data");
        }

        try
        {
            // Create message with correlation ID
            var message = new ServiceBusMessage(JsonConvert.SerializeObject(request));
            message.MessageId = correlationId;

            // Publish to Service Bus
            await _serviceBusPublisher.PublishAsync(message);

            _logger.LogInformation($"[{correlationId}] Published to Service Bus");

            return Accepted(new { correlationId });
        }
        catch (Exception ex)
        {
            _logger.LogError($"[{correlationId}] Error: {ex.Message}");
            return StatusCode(503, "Service temporarily unavailable");
        }
    }

    [HttpGet]
    [ProduceResponseType(200)]
    public async Task<IActionResult> GetEvents(
        [FromQuery] string? userId = null,
        [FromQuery] string? type = null,
        [FromQuery] DateTime? dateFrom = null,
        [FromQuery] DateTime? dateTo = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 50)
    {
        if (pageSize > 500) pageSize = 500;

        EventType? eventType = null;
        if (!string.IsNullOrEmpty(type) && Enum.TryParse<EventType>(type, out var parsedType))
            eventType = parsedType;

        var result = await _repository.GetFilteredAsync(
            userId, eventType, dateFrom, dateTo, page, pageSize);

        return Ok(result);
    }
}
```

---

## 4. Service Bus Queue Message Format

### Message Structure

**Queue Name:** `event-hub-queue`

**Message Body (JSON):**
```json
{
    "userId": "user123",
    "type": "Click",
    "description": "Clicked checkout button"
}
```

**Message Headers:**
```
MessageId: [correlation-id from API]
ContentType: application/json
```

### Service Bus Publisher Service

```csharp
// EventHub.API/Services/ServiceBusPublisher.cs
public interface IServiceBusPublisher
{
    Task PublishAsync(ServiceBusMessage message);
}

public class ServiceBusPublisher : IServiceBusPublisher
{
    private readonly ServiceBusClient _client;
    private readonly ServiceBusSender _sender;
    private readonly ILogger<ServiceBusPublisher> _logger;

    public ServiceBusPublisher(IConfiguration config, ILogger<ServiceBusPublisher> logger)
    {
        _logger = logger;
        var connectionString = config.GetConnectionString("ServiceBus");
        _client = new ServiceBusClient(connectionString);
        _sender = _client.CreateSender("event-hub-queue");
    }

    public async Task PublishAsync(ServiceBusMessage message)
    {
        try
        {
            await _sender.SendMessageAsync(message);
            _logger.LogInformation($"Published message: {message.MessageId}");
        }
        catch (Exception ex)
        {
            _logger.LogError($"Failed to publish: {ex.Message}");
            throw;
        }
    }
}
```

---

## 5. Azure Function - Event Processor

### Function Trigger & Implementation

```csharp
// EventHub.Functions/EventProcessingFunction.cs
public static class EventProcessingFunction
{
    [FunctionName("ProcessEventFromQueue")]
    public static async Task Run(
        [ServiceBusTrigger("event-hub-queue", Connection = "ServiceBusConnection")] 
        ServiceBusReceivedMessage message,
        ServiceBusClient client,
        IAsyncCollector<ServiceBusMessage> deadLetterQueue,
        IHubContext<EventHub> hubContext,
        IEventRepository repository,
        ILogger log)
    {
        string correlationId = message.MessageId ?? "unknown";
        
        try
        {
            log.LogInformation($"[{correlationId}] Processing message");

            // Deserialize
            var json = message.Body.ToString();
            var request = JsonConvert.DeserializeObject<CreateEventRequest>(json);

            if (request == null)
            {
                log.LogError($"[{correlationId}] Failed to deserialize message");
                return; // Dead-letter will happen automatically on max delivery
            }

            // Create Event
            var @event = new Event
            {
                Id = Guid.NewGuid(),
                UserId = request.UserId,
                Type = Enum.Parse<EventType>(request.Type),
                Description = request.Description,
                CreatedAt = DateTime.UtcNow,
                ProcessedAt = null
            };

            // Persist to database
            await repository.CreateAsync(@event);
            log.LogInformation($"[{correlationId}] Persisted event: {request.UserId}");

            // Mark as processed
            await repository.MarkAsProcessedAsync(@event.Id);

            // Broadcast to SignalR clients
            var eventDto = new EventDto
            {
                Id = @event.Id,
                UserId = @event.UserId,
                Type = @event.Type.ToString(),
                Description = @event.Description,
                CreatedAt = @event.CreatedAt
            };

            await hubContext.Clients.All.SendAsync("ReceiveEvent", eventDto);
            log.LogInformation($"[{correlationId}] Broadcasted to clients");
        }
        catch (Exception ex)
        {
            log.LogError($"[{correlationId}] Error processing message: {ex.Message}");
            // Service Bus will automatically retry and eventually dead-letter
            throw;
        }
    }
}

public class CreateEventRequest
{
    public string UserId { get; set; } = null!;
    public string Type { get; set; } = null!;
    public string Description { get; set; } = null!;
}

public class EventDto
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = null!;
    public string Type { get; set; } = null!;
    public string Description { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}
```

---

## 6. SignalR Hub Methods

### Backend Hub

```csharp
// EventHub.API/Hubs/EventHub.cs
using Microsoft.AspNetCore.SignalR;

public class EventHub : Hub<IEventHubClient>
{
    private readonly ILogger<EventHub> _logger;

    public EventHub(ILogger<EventHub> logger)
    {
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation($"Client connected: {Context.ConnectionId}");
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation($"Client disconnected: {Context.ConnectionId}");
        await base.OnDisconnectedAsync(exception);
    }
}

public interface IEventHubClient
{
    Task ReceiveEvent(EventDto @event);
}
```

### Program.cs Setup

```csharp
// In Program.cs
var builder = WebApplicationBuilder.CreateBuilder(args);

builder.Services.AddSignalR();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:4200")
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

var app = builder.Build();

app.UseCors();
app.MapHub<EventHub>("/event-hub");

// ... other config
```

### Frontend SignalR Service

```typescript
// frontend/src/app/services/signalr.service.ts
import { Injectable } from '@angular/core';
import { HubConnection, HubConnectionBuilder, HubConnectionState } from '@aspnet/signalr';
import { Subject } from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class SignalrService {
  private hubConnection?: HubConnection;
  private eventReceived$ = new Subject<any>();

  constructor() {
    this.hubConnection = new HubConnectionBuilder()
      .withUrl('http://localhost:5000/event-hub')
      .withAutomaticReconnect()
      .build();

    this.hubConnection.on('ReceiveEvent', (event: any) => {
      this.eventReceived$.next(event);
    });
  }

  connect(): void {
    if (this.hubConnection && this.hubConnection.state === HubConnectionState.Disconnected) {
      this.hubConnection.start();
    }
  }

  disconnect(): void {
    if (this.hubConnection) {
      this.hubConnection.stop();
    }
  }

  getEvents() {
    return this.eventReceived$.asObservable();
  }

  isConnected(): boolean {
    return this.hubConnection?.state === HubConnectionState.Connected;
  }
}
```

---

## 7. Event Repository Interface

```csharp
// EventHub.Core/Interfaces/IEventRepository.cs
public interface IEventRepository
{
    Task CreateAsync(Event @event);
    Task<Event?> GetByIdAsync(Guid id);
    Task<EventsListResponse> GetFilteredAsync(
        string? userId,
        EventType? type,
        DateTime? dateFrom,
        DateTime? dateTo,
        int page,
        int pageSize);
    Task MarkAsProcessedAsync(Guid id);
}

// EventHub.Data/Repositories/EventRepository.cs
public class EventRepository : IEventRepository
{
    private readonly EventHubDbContext _context;
    private readonly ILogger<EventRepository> _logger;

    public async Task CreateAsync(Event @event)
    {
        _context.Events.Add(@event);
        await _context.SaveChangesAsync();
        _logger.LogInformation($"Event created: {@event.Id}");
    }

    public async Task<Event?> GetByIdAsync(Guid id)
    {
        return await _context.Events.FindAsync(id);
    }

    public async Task<EventsListResponse> GetFilteredAsync(
        string? userId,
        EventType? type,
        DateTime? dateFrom,
        DateTime? dateTo,
        int page,
        int pageSize)
    {
        var query = _context.Events.AsQueryable();

        if (!string.IsNullOrEmpty(userId))
            query = query.Where(e => e.UserId == userId);

        if (type.HasValue)
            query = query.Where(e => e.Type == type);

        if (dateFrom.HasValue)
            query = query.Where(e => e.CreatedAt >= dateFrom);

        if (dateTo.HasValue)
            query = query.Where(e => e.CreatedAt <= dateTo);

        var total = await query.CountAsync();
        var events = await query
            .OrderByDescending(e => e.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return new EventsListResponse
        {
            Data = events.Select(e => new EventResponse
            {
                Id = e.Id,
                UserId = e.UserId,
                Type = e.Type.ToString(),
                Description = e.Description,
                CreatedAt = e.CreatedAt
            }).ToList(),
            Total = total,
            Page = page,
            PageSize = pageSize,
            TotalPages = (total + pageSize - 1) / pageSize
        };
    }

    public async Task MarkAsProcessedAsync(Guid id)
    {
        var @event = await _context.Events.FindAsync(id);
        if (@event != null)
        {
            @event.ProcessedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
        }
    }
}
```

---

## 8. Quick Start - Dependencies & Wiring

### Backend appsettings.json

```json
{
  "Logging": {
    "LogLevel": {
      "Default": "Information"
    }
  },
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost;Database=EventHub;Trusted_Connection=true;Encrypt=false;",
    "ServiceBus": "Endpoint=sb://[namespace].servicebus.windows.net/;SharedAccessKeyName=RootManageSharedAccessKey;SharedAccessKey=[key]"
  },
  "AllowedHosts": "*"
}
```

### Backend Program.cs

```csharp
var builder = WebApplicationBuilder.CreateBuilder(args);

// Add services
builder.Services.AddControllers();
builder.Services.AddSignalR();
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("http://localhost:4200")
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials();
    });
});

// Database
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<EventHubDbContext>(options =>
    options.UseSqlServer(connectionString));

// Repositories
builder.Services.AddScoped<IEventRepository, EventRepository>();
builder.Services.AddScoped<IServiceBusPublisher, ServiceBusPublisher>();

// Service Bus
builder.Services.AddSingleton<ServiceBusClient>();

var app = builder.Build();

// Middleware
app.UseRouting();
app.UseCors();
app.UseAuthorization();

app.MapControllers();
app.MapHub<EventHub>("/event-hub");

app.Run();
```

### Frontend EventService

```typescript
// frontend/src/app/services/event.service.ts
import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

@Injectable({
  providedIn: 'root'
})
export class EventService {
  private apiUrl = 'http://localhost:5000/api/events';

  constructor(private http: HttpClient) { }

  submitEvent(userId: string, type: string, description: string): Observable<any> {
    return this.http.post(`${this.apiUrl}`, {
      userId,
      type,
      description
    });
  }

  getEvents(userId?: string, type?: string, page: number = 1, pageSize: number = 50): Observable<any> {
    let params = new HttpParams()
      .set('page', page.toString())
      .set('pageSize', pageSize.toString());

    if (userId) params = params.set('userId', userId);
    if (type) params = params.set('type', type);

    return this.http.get<any>(this.apiUrl, { params });
  }
}
```

---

## 9. Key Implementation Notes

✅ **What's Included:**
- Complete project structure
- Database schema with indexes
- API contracts (request/response)
- Service Bus message format
- SignalR hub & client integration
- Repository pattern with full implementation
- All code ready to copy-paste into projects

⏭️ **Not Included (See PRD for details):**
- Comprehensive error handling & retry strategies
- Load testing configurations
- Advanced performance optimization
- Security hardening details
- CI/CD pipeline setup
- Monitoring/alerting configuration

---

**This spec is ready for immediate development. Follow the code examples exactly for a MVP implementation.**