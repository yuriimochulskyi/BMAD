# Design Decisions & Trade-offs

This document explains the key architectural decisions made in the Event Hub project, including rationale and trade-offs considered.

---

## 1. Azure SQL vs Cosmos DB

**Decision:** Azure SQL Database (LocalDB for development)

**Rationale:**
- Event structure is relational with fixed schema (Id, UserId, Type, Description, CreatedAt)
- ACID transactions ensure data consistency
- Strong consistency needed for event tracking
- Cost-effective for demo scale
- Entity Framework Core provides excellent SQL Server support
- Familiar query patterns for filtering and pagination

**Trade-off:**
- Limited horizontal scaling compared to Cosmos DB (acceptable for demo scale)
- Cosmos DB would offer better geo-distribution (not required for this use case)
- Schema changes require migrations (vs. schemaless Cosmos DB)

**Migration path:** If global distribution or massive scale needed, migrate to Cosmos DB with minimal code changes (repository abstraction helps).

---

## 2. Service Bus Queue vs Topic

**Decision:** Azure Service Bus Queue

**Rationale:**
- Single consumer pattern (Azure Function processes and persists)
- Simpler implementation and configuration
- Lower cost (Topics have additional pricing)
- Sufficient for current requirements
- Guaranteed delivery with dead-letter support

**Trade-off:**
- Cannot add multiple subscribers without refactoring to Topics
- Point-to-point communication only

**Migration path:** Easy upgrade to Topic/Subscription model when needed for:
- Analytics pipeline subscriber
- Notification service subscriber
- Event archival subscriber

---

## 3. Asynchronous Processing (202 Accepted Pattern)

**Decision:** API returns 202 Accepted immediately after publishing to Service Bus

**Rationale:**
- Non-blocking API - user doesn't wait for database write
- Scalable under high load (queues absorb traffic spikes)
- Decouples API response time from processing time
- Improved perceived performance in UI
- Fault tolerance - events survive temporary DB outages

**Trade-off:**
- Events appear in list with slight delay (1-5 seconds typically)
- User doesn't see immediate database confirmation
- Requires additional infrastructure (Service Bus, Function)

**Mitigation:** SignalR provides real-time updates, so users see events appear within seconds without polling.

---

## 4. Repository Pattern

**Decision:** Use Repository pattern with IEventRepository interface

**Rationale:**
- Abstraction enables unit testing with mocks
- Centralizes all data access logic in one place
- Future flexibility (add caching, switch ORM, add Dapper for performance)
- Separates domain logic from persistence concerns
- Consistent data access patterns across application

**Trade-off:**
- Additional abstraction layer adds some complexity
- For simple CRUD operations, might be considered over-engineering
- Slight performance overhead from abstraction

**Justified:** Demonstrates enterprise architecture knowledge and enables testability.

---

## 5. Reactive Forms vs Template-Driven Forms

**Decision:** Angular Reactive Forms

**Rationale:**
- Type-safe with TypeScript integration
- Better for complex validation scenarios
- Easier to unit test (no DOM dependency)
- More explicit and easier to review
- Industry standard for enterprise Angular applications
- Programmatic form control

**Trade-off:**
- More verbose than template-driven forms
- Steeper learning curve for simple forms
- More boilerplate code

**Justified:** Industry standard for enterprise applications, demonstrates Angular best practices.

---

## 6. No Authentication

**Decision:** Skip authentication for demo implementation

**Rationale:**
- Not explicitly required in original specifications
- Focus on core architecture and event processing
- Reduces complexity for demo purposes
- Authentication would add Azure AD B2C dependency

**Where authentication would be implemented:**
- **Frontend:** AuthService, HTTP interceptor for JWT tokens
- **Backend:** `[Authorize]` attribute, JWT validation middleware
- **Azure:** Managed Identity for service-to-service auth
- **SignalR:** Authenticated hub connections

**Production recommendation:** Add Azure AD B2C or similar identity provider.

---

## 7. Error Handling Strategy

**Decision:** Layered error handling with consistent responses

**Implementation:**
```
Frontend:
  └── HTTP Interceptor → ErrorHandlerService → User-friendly messages

Backend:
  └── Global Exception Middleware → Consistent JSON error responses

Azure Function:
  └── Try-catch blocks → Structured logging → Dead-letter queue
```

**Rationale:**
- Consistent error format across all layers
- Centralized logging for debugging
- User-friendly messages (no stack traces to users)
- Correlation IDs for tracing

**Error Response Format:**
```json
{
  "error": "User-friendly message",
  "correlationId": "ABC123"
}
```

---

## 8. Logging Approach

**Decision:** Structured logging with built-in ILogger

**Implementation:**
```csharp
_logger.LogInformation(
    "[{CorrelationId}] Event received: UserId={UserId}, Type={Type}",
    correlationId, request.UserId, request.Type);
```

**Rationale:**
- Built-in .NET logging is sufficient for demo
- Structured format ready for Application Insights
- Correlation IDs enable end-to-end tracing
- Log levels (Information, Warning, Error) appropriately used

**Trade-off:**
- Could use Serilog for richer logging (sinks, enrichers)
- Built-in logger has fewer features

**Justified:** Built-in ILogger integrates seamlessly with Azure and is sufficient for this scope.

---

## 9. CORS Configuration

**Decision:** Configured for localhost:4200 in development

**Implementation:**
```csharp
policy.WithOrigins("http://localhost:4200")
      .AllowAnyMethod()
      .AllowAnyHeader()
      .AllowCredentials(); // Required for SignalR
```

**Rationale:**
- AllowCredentials required for SignalR WebSocket connections
- Specific origin rather than wildcard for security
- Development-appropriate configuration

**Production consideration:**
- Use environment-specific origins from configuration
- Configure Azure App Service CORS settings
- Consider Azure Front Door for production CORS handling

---

## 10. Mock Service Bus for Local Development

**Decision:** Implement MockServiceBusPublisher for local development

**Implementation:**
```csharp
if (string.IsNullOrEmpty(serviceBusConnectionString))
{
    builder.Services.AddSingleton<IServiceBusPublisher, MockServiceBusPublisher>();
}
else
{
    builder.Services.AddSingleton<IServiceBusPublisher, ServiceBusPublisher>();
}
```

**Rationale:**
- No Azure subscription required for local development
- Faster development iteration
- Events still flow through entire pipeline (save + SignalR broadcast)
- Easy switch to real Service Bus with connection string

**Trade-off:**
- Mock doesn't test actual Service Bus behavior
- No retry/dead-letter testing locally

**Mitigation:** Real ServiceBusPublisher code exists and is tested when connection string is provided.

---

## 11. Angular Standalone Components

**Decision:** Use Angular 18 Standalone Components (no NgModule)

**Rationale:**
- Modern Angular best practice
- Simpler component structure
- Better tree-shaking
- Faster compilation
- Reduced boilerplate

**Trade-off:**
- Less familiar to developers used to NgModule pattern
- Some third-party libraries may not fully support

**Justified:** Angular 18 recommends standalone components as the default approach.

---

## 12. SignalR for Real-Time Updates

**Decision:** Implement SignalR Hub for live event broadcasting

**Rationale:**
- Native to ASP.NET Core (no additional dependencies)
- WebSocket with automatic fallback to long-polling
- Built-in connection management
- Scales with Azure SignalR Service if needed

**Trade-off:**
- Adds complexity vs. simple polling
- Requires persistent connections
- State management for connection status

**Benefits:**
- Instant event visibility (no polling delay)
- Better user experience
- Reduced server load (no repeated GET requests)

---

## 13. Entity Framework Core vs Dapper

**Decision:** Entity Framework Core 8

**Rationale:**
- Automatic migrations
- LINQ query syntax
- Change tracking
- Built-in connection pooling
- Integration with ASP.NET Core DI

**Trade-off:**
- Slightly slower than raw Dapper for simple queries
- More memory usage from change tracking
- Learning curve for complex queries

**Justified:** Productivity benefits outweigh performance overhead for this scale.

---

## 14. LocalDB for Development

**Decision:** SQL Server LocalDB for local development

**Rationale:**
- Zero configuration required
- Included with Visual Studio
- Full SQL Server compatibility
- No Docker required
- Automatic database creation via EF Core

**Trade-off:**
- Windows-only (use Docker SQL Server on Mac/Linux)
- Limited to single instance

**Alternative:** Docker-based SQL Server for cross-platform development.

---

## Summary Matrix

| Decision | Priority | Complexity | Scalability |
|----------|----------|------------|-------------|
| Azure SQL | Correctness | Low | Medium |
| Service Bus Queue | Simplicity | Low | High |
| 202 Async Pattern | Performance | Medium | High |
| Repository Pattern | Testability | Medium | N/A |
| Reactive Forms | Maintainability | Medium | N/A |
| No Auth | Simplicity | Low | N/A |
| Layered Errors | Reliability | Medium | N/A |
| ILogger | Simplicity | Low | Medium |
| Mock Service Bus | Developer Experience | Low | N/A |
| SignalR | User Experience | Medium | High |

---

## Future Considerations

1. **If scaling beyond 10K events/day:** Consider Cosmos DB with partition key on UserId
2. **If multiple consumers needed:** Migrate to Service Bus Topics
3. **If global users:** Add Azure SignalR Service for managed WebSockets
4. **If complex queries:** Add dedicated read model or Elasticsearch
5. **If audit requirements:** Add Event Sourcing pattern
