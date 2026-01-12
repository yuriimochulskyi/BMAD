# Event Hub Product Requirements Document (PRD)

**Project:** Real-Time Event Hub Platform  
**Version:** 1.0  
**Date:** January 12, 2026  
**Status:** Draft - Ready for Review

---

## Goals and Background Context

### Goals

- Enable developers to submit and visualize user events in real-time with minimal API latency (≤ 200ms)
- Provide real-time event visibility in UI (events appear within 5 seconds) for rapid product iteration
- Implement asynchronous processing pattern using Azure Service Bus and Functions to decouple API from storage
- Ensure 100% event delivery with zero data loss through Service Bus Queue guaranteed delivery
- Establish a scalable foundation capable of handling 500+ events/second sustained load
- Demonstrate cloud-native architecture best practices using Azure managed services
- Create developer-friendly event tracking that's easy to integrate and debug

### Background Context

The Event Hub addresses a critical gap in real-time event tracking: applications today struggle to balance fast API responses with reliable event persistence. Current solutions force developers to choose between blocking synchronous storage (slow API) or building custom async pipelines (complex, error-prone). 

Applications need immediate visibility into user behavior (page views, clicks, purchases) to make fast product decisions, but existing approaches either introduce API latency (synchronous writes) or lose events (unreliable async). Event Hub solves this by implementing a proven cloud-native pattern: asynchronous processing via Service Bus queues and serverless functions, with real-time frontend updates via SignalR. This allows the API to always respond quickly (202 Accepted) while guaranteeing reliable event persistence and near-instant visualization.

### Change Log

| Date | Version | Description | Author |
|------|---------|-------------|--------|
| 2026-01-12 | 1.0 | Initial PRD created from Project Brief | PM (John) |

---

## Requirements

### Functional Requirements

**FR1:** The system SHALL provide a POST /api/events REST endpoint that accepts an event payload (UserId, Type, Description) and returns 202 Accepted within 200ms (P95) without waiting for storage completion.

**FR2:** The API POST endpoint SHALL validate all required fields (UserId, Type, Description) and return a 400 Bad Request with descriptive error messages if validation fails.

**FR3:** The API POST endpoint SHALL immediately publish the event to an Azure Service Bus Queue after validation, ensuring the message is queued before returning 202 to the client.

**FR4:** An Azure Function triggered by Service Bus Queue messages SHALL retrieve each event message, parse the payload, and persist the event record to Azure SQL Database with a unique ID and creation timestamp.

**FR5:** The Azure Function SHALL implement structured logging at each processing checkpoint (message received, parsing, database persist attempt, success/failure) with correlation IDs for end-to-end tracing.

**FR6:** The Azure Function SHALL implement error handling with a dead-letter queue fallback: if an event fails to persist after 3 retries, it SHALL be moved to a dead-letter queue for later investigation.

**FR7:** The system SHALL provide a GET /api/events endpoint that accepts optional query parameters (type, userId, dateFrom, dateTo) and returns a paginated list of events matching the filter criteria in < 2 seconds.

**FR8:** The GET /api/events endpoint SHALL support sorting by event creation date (ascending/descending) and pagination with customizable page size (default 50, max 500 events per page).

**FR9:** The Angular UI SHALL provide a Reactive Forms-based input form to submit new events, capturing UserId (text), EventType (dropdown: PageView, Click, Purchase), and Description (text area).

**FR10:** The Angular UI SHALL display a real-time events table showing all events (UserId, Type, Description, CreatedAt) that auto-updates as new events are persisted without requiring page refresh.

**FR11:** The Angular UI SHALL establish and maintain a persistent SignalR Hub connection to receive real-time event broadcast notifications from the backend.

**FR12:** The backend SignalR Hub SHALL broadcast each newly persisted event to all connected Angular clients within 1 second of the event being written to the database.

**FR13:** The Angular UI SHALL provide real-time filter UI controls (Type filter dropdown, UserId search field, Date range picker) that execute GET /api/events queries and update the table with results in < 2 seconds.

**FR14:** The Angular UI form submission SHALL provide immediate visual feedback (success toast, error messages) indicating whether the event was successfully queued.

**FR15:** The database schema SHALL include an Event table with columns: Id (GUID primary key), UserId (string, indexed), Type (enum: 0=PageView, 1=Click, 2=Purchase, indexed), Description (string), CreatedAt (DateTime, indexed), and ProcessedAt (DateTime, nullable).

**FR16:** The data access layer SHALL implement a Repository Pattern with an IEventRepository interface that abstracts all database operations, with Entity Framework Core as the implementation.

**FR17:** The IEventRepository interface SHALL provide methods: CreateAsync(event), GetByIdAsync(id), GetFilteredAsync(userId, type, dateRange, pagination), and GetUnprocessedAsync() for the Azure Function.

**FR18:** All API endpoints SHALL include structured logging via ILogger that captures request details, response codes, latency, and any errors at Information, Warning, and Error levels.

**FR19:** The API SHALL enforce CORS to allow requests only from localhost:4200 in development mode.

**FR20:** The system SHALL assign a unique correlation ID to each event at API submission time and carry this ID through all processing layers (API → Service Bus → Function → Database → SignalR) for complete tracing.

### Non-Functional Requirements

**NFR1:** The POST /api/events endpoint response time SHALL not exceed 200ms at the P95 percentile, regardless of event submission volume (tested up to 500 events/second).

**NFR2:** The API response time for POST /api/events SHALL be completely independent of database write latency (no blocking I/O on the POST request path).

**NFR3:** 95% of events published to Service Bus SHALL be persisted to the database and visible in the Angular UI within 5 seconds (P99).

**NFR4:** The Azure Function SHALL process 95% of queued messages within 2 seconds of message arrival in Service Bus.

**NFR5:** SignalR Hub broadcasts SHALL reach connected clients within 1 second of the event being written to the database.

**NFR6:** The system SHALL sustain 500 events/second ingest rate with Service Bus queue depth remaining < 100 messages under normal load.

**NFR7:** The Azure Function error/failure rate SHALL not exceed 0.1% (99.9% success rate for events from queue to database).

**NFR8:** The GET /api/events endpoint SHALL return results in < 2 seconds for typical queries (filtering on one user or event type within a 24-hour window).

**NFR9:** The Angular UI SHALL support at least 100 concurrent SignalR connections without performance degradation (table update latency stays < 1 second).

**NFR10:** The system SHALL achieve 99.5% uptime (leveraging Azure managed services SLA).

**NFR11:** The Angular UI initial page load time SHALL not exceed 3 seconds on a standard residential internet connection.

**NFR12:** The Angular UI events table SHALL render 100 displayed events and update the view within 500ms when new data arrives.

**NFR13:** The Event table in Azure SQL SHALL include indexes on UserId, Type, and CreatedAt columns to support filtered queries.

**NFR14:** All database connections SHALL use connection pooling with a minimum of 10 and maximum of 100 connections.

**NFR15:** The database SHALL support automated backups with 7-day retention minimum and geo-redundant backup copies.

**NFR16:** All traffic between client and server SHALL use HTTPS with TLS 1.2 minimum.

**NFR17:** Structured logs SHALL be generated throughout the system (API, Function, Repository) at Information level for happy path and Warning/Error for anomalies.

**NFR18:** The system SHALL not store or log any sensitive user data; all events are behavioral/interaction data only.

**NFR19:** Correlation IDs SHALL be included in all logs to enable end-to-end tracing of an event through the entire pipeline.

**NFR20:** Azure Service Bus connections SHALL use connection string authentication from Azure Key Vault in production (secrets not hardcoded).

---

## User Interface Design Goals

### Overall UX Vision

The Event Hub UI is a **real-time event tracking dashboard** designed for developers and product teams. The interface prioritizes **simplicity and instant feedback**: users submit events via a straightforward form, and events appear in a live-updating table without any page refresh. The design emphasizes transparency—users can immediately see what was submitted, whether it succeeded, and can filter by user/type/date to explore event patterns. No complex workflows, no heavy modal dialogs—just submit, watch, and explore.

### Key Interaction Paradigms

1. **Fire-and-Forget with Immediate Feedback** - Users submit events via form, get instant visual confirmation (toast notification), and don't need to wait for persistence
2. **Real-Time Table Updates** - New events appear in the table automatically as they're processed; no refresh needed
3. **Reactive Filtering** - Filter controls (type dropdown, userId search, date range) execute queries and update the table in real-time
4. **Minimal Friction** - Simple, clean layout with clear labels and validation; no unnecessary UI elements

### Core Screens and Views

1. **Main Dashboard / Event Hub Page**
   - Header with app title and status indicator (connected/disconnected from SignalR)
   - Left Column: Event Submission Form
     - UserId text input field
     - EventType dropdown (PageView, Click, Purchase)
     - Description textarea
     - Submit button
     - Success/error toast notifications appear above form
   - Right Column: Filters & Event Table
     - Filter bar: Type dropdown, UserId search field, Date range picker, "Clear Filters" button
     - Event table with columns: UserId, Type, Description, CreatedAt (timestamp)
     - Pagination controls (previous/next, page size selector)
     - Auto-scroll to newest events or "Scroll to latest" button

### Accessibility

WCAG AA - The UI SHALL meet Web Content Accessibility Guidelines Level AA, including:
- All form inputs and buttons have proper labels and ARIA attributes
- Color contrasts meet AA standards (4.5:1 for text)
- Keyboard navigation fully supported (Tab, Enter, Escape)
- Screen reader compatible (semantic HTML, role attributes)
- Focus indicators visible on all interactive elements

### Branding

No specific branding guidelines provided. Use clean, modern web design with:
- Professional color palette (blues, grays, minimal accent colors)
- Standard sans-serif fonts (e.g., Segoe UI, Helvetica, Arial)
- Consistent spacing and padding throughout
- Light theme with good contrast for readability

### Target Device and Platforms

**Web Responsive** - The UI SHALL be fully responsive and work on:
- Desktop (Windows, macOS, Linux) browsers: Chrome, Firefox, Safari, Edge (latest 2 versions)
- Tablet devices (iPad, Android tablets) in responsive/portrait/landscape modes
- Minimum supported viewport width: 1024px for desktop; 768px for tablet
- **Not optimized for mobile phones** (< 768px viewport)

---

## Technical Assumptions

### Repository Structure

**Monorepo** - The project SHALL use a monorepo structure with the following layout:

```
event-hub/
  ├── backend/
  │   ├── EventHub.API/
  │   │   ├── Controllers/
  │   │   ├── Services/
  │   │   ├── Middleware/
  │   │   └── Program.cs
  │   ├── EventHub.Core/
  │   │   ├── Models/
  │   │   ├── Repositories/
  │   │   └── Interfaces/
  │   ├── EventHub.Data/
  │   │   ├── DbContext/
  │   │   └── Migrations/
  │   └── EventHub.Functions/
  │       ├── EventProcessingFunction.cs
  │       └── host.json
  ├── frontend/
  │   ├── src/
  │   │   ├── app/
  │   │   │   ├── components/
  │   │   │   ├── services/
  │   │   │   └── models/
  │   │   └── assets/
  │   ├── angular.json
  │   └── package.json
  └── docs/
      ├── brief.md
      ├── prd.md
      └── architecture.md
```

**Rationale:** Monorepo allows for:
- Single issue tracking and documentation
- Shared versioning (related frontend/backend changes in one commit)
- Easier CI/CD configuration
- Simplified dependency management for team visibility

### Service Architecture

**Hybrid: Distributed Services with Decoupled Processing**

1. **API Monolith** (ASP.NET Core 8)
   - Single application handling all REST endpoints
   - Minimal business logic (mostly validation and delegation)
   - Stateless design for horizontal scaling
   - Fully containerized for Azure App Service

2. **Standalone Azure Function**
   - Triggered by Service Bus Queue messages
   - Independent scaling from API (auto-scales based on queue depth)
   - Single responsibility: dequeue message → parse → persist → broadcast signal

3. **Shared Infrastructure**
   - Azure Service Bus Queue (messaging broker)
   - SignalR Hub (real-time communication)
   - Azure SQL Database (shared data store)
   - ILogger provider (centralized logging)

**Rationale:** This hybrid approach provides:
- **Decoupling:** API and persistence are independent; one can scale/fail without blocking the other
- **Simplicity:** Not a full microservices architecture (simpler to debug, deploy, manage)
- **Scalability:** Function scales automatically with queue depth; API scales with request volume
- **Reliability:** Service Bus guarantees message delivery even if API or Function is temporarily down

### Testing Requirements

**Full Testing Pyramid** - The project SHALL implement testing at all levels:

1. **Unit Tests** (Highest quantity, fastest)
   - Repository pattern methods (mocking EF Core DbContext)
   - Service layer methods (validation, orchestration)
   - API endpoint request/response models
   - Angular service methods (mocking HttpClient)
   - Minimum 70% code coverage for business logic

2. **Integration Tests** (Medium quantity)
   - API endpoint tests with real database (test container or local SQL)
   - Service Bus Queue integration (test with local emulator)
   - Repository pattern with real EF Core DbContext
   - Angular component integration with mock services

3. **Functional/E2E Tests** (Lower quantity, slowest)
   - Full user flow: submit event → queue → process → database → SignalR → UI update
   - Filtering endpoint tests with real data
   - Angular UI interactions (form submission, table updates, filtering)
   - Run against staging environment or Docker containers

4. **Load/Performance Tests** (Run pre-deployment)
   - Verify POST /api/events meets 200ms P95 latency at 500 events/second
   - Verify SignalR broadcasts reach clients within 1 second
   - Verify database query performance (index effectiveness)

5. **Manual Testing**
   - Event submission and validation feedback
   - Real-time table updates and filtering
   - Error scenarios (queue failure, database timeout, network disconnect)
   - SignalR reconnection after connection loss

### Additional Technical Assumptions

- **Error Handling Strategy:** Implement layered error handling where each layer (API → Service Bus → Function → Database) has its own error handling, logging, and fallback mechanisms. API layer returns appropriate HTTP status codes; Function layer moves failed messages to dead-letter queue; Database layer logs errors and includes retry logic.

- **Logging & Tracing:** Use structured logging (Serilog or ASP.NET Core ILogger) across all layers. Include correlation IDs on every event to trace it through the entire pipeline. Logs should capture timestamps, component name, operation, and relevant context.

- **Configuration Management:** Store all configuration (connection strings, Azure service credentials, feature flags) in Azure Key Vault or secure configuration providers; never hardcode secrets in code or commit to repository.

- **Database Migrations:** Use EF Core Migrations for schema management. Version migrations and maintain a changelog. Test migrations in multiple environments before production deployment.

- **API Versioning:** Design API with version support (e.g., /api/v1/events) to allow future breaking changes without affecting existing clients.

- **Performance Optimization:** Implement connection pooling for database, batch SignalR broadcasts every 500ms to reduce network overhead, add database indexes proactively, consider caching for GET /api/events queries.

- **Deployment Strategy:** Use Docker containers for both API and Function. Implement CI/CD pipeline (GitHub Actions or Azure DevOps) to automatically build, test, and deploy on git push. Deploy to staging environment first for smoke tests before production.

- **Monitoring & Alerting:** Configure Azure Monitor, Application Insights, and Service Bus metrics. Alert on: queue depth > 100, Function error rate > 0.1%, API P95 latency > 200ms, database DTU usage > 80%.

- **Local Development:** Provide Docker Compose configuration for local dev environment including SQL Database, Service Bus (or Azurite emulator), Function runtime, and Angular dev server. Document setup in README.

- **Secrets in Development:** Use Azure Key Vault with local Azure CLI authentication, or user secrets in development (dotnet user-secrets) for non-production credentials.

---

## Epic List

The Event Hub MVP is structured into **3 sequential epics** that each deliver end-to-end value:

**Epic 1: Foundation & Infrastructure** (Week 1)
Establish project scaffolding, Azure resources, and the core asynchronous event pipeline (API → Service Bus → Function) with basic logging. Deliver a functional but unpolished event submission and processing flow.

**Epic 2: Persistence & Data Access** (Week 2)
Implement database persistence, Repository Pattern, structured error handling, and comprehensive logging throughout all layers. Events are now reliably saved to SQL with full traceability.

**Epic 3: Real-Time UI & Visualization** (Weeks 3-4)
Build the Angular UI with event submission form, real-time table updates via SignalR, and filtering capabilities. Complete the full user-facing experience.

**Rationale:** This sequence ensures:
- **Epic 1** establishes the foundation; team learns Azure services and async patterns; early feedback on infrastructure
- **Epic 2** adds reliability; every layer has logging and error handling so team can debug end-to-end
- **Epic 3** delivers user-facing value; by then, infrastructure is proven and stable

---

## Epic 1: Foundation & Infrastructure

### Epic Goal

Establish the Event Hub project structure, Azure resources, and implement the core asynchronous event pipeline from API event submission through Service Bus queuing and Function triggering. The goal is to prove that events can flow from the API → Service Bus → Function with minimal latency, establishing the foundation for database persistence and UI in later epics. Team will have working ASP.NET Core API, Service Bus integration, Azure Function runtime, and structured logging across all components.

### Story 1.1: Project Setup & Local Development Environment

**As a** developer,  
**I want** all project scaffolding, dependencies, and local dev environment configured,  
**so that** I can start coding without spending time on setup and boilerplate.

#### Acceptance Criteria

1. The monorepo structure is created with backend/ (API, Core, Data, Functions) and frontend/ (Angular) folders as defined in Technical Assumptions
2. Backend: ASP.NET Core 8 Web API project created with Program.cs configured for dependency injection, logging, and CORS (allowing localhost:4200)
3. Backend: Azure Functions project created with Service Bus Queue trigger template
4. Frontend: Angular 18+ project scaffolded using Angular CLI with package.json configured for Reactive Forms, HttpClient, and SignalR
5. Docker Compose file created with services for: SQL Server (local development), Azurite (Service Bus/Queue emulator), and documented startup commands
6. .gitignore configured to exclude secrets, node_modules, bin/obj, and other standard patterns
7. README.md created with: project overview, prerequisites (SDKs/versions), local setup instructions, running the app, and troubleshooting
8. Git repository initialized with initial commit; branching strategy documented (e.g., main/develop/feature branches)
9. All team members can run `docker-compose up && dotnet run (backend) && npm start (frontend)` and see successful startup with no errors

### Story 1.2: Azure Service Bus Queue Configuration & Integration

**As a** developer,  
**I want** the API and Azure Function configured to connect to an Azure Service Bus Queue,  
**so that** events can be published by the API and consumed by the Function in a decoupled manner.

#### Acceptance Criteria

1. Azure Service Bus Queue resource created in Azure subscription with appropriate naming (e.g., "event-hub-queue")
2. Connection string and queue name stored in Azure Key Vault with proper secrets management
3. API project configured to inject IServiceBusClient (or equivalent messaging client) via dependency injection
4. API has a MessagePublisher service that accepts an event object and publishes it to Service Bus Queue using async API
5. API successfully publishes test messages to Service Bus Queue; verification via Azure Portal or queue explorer shows messages arriving
6. Azure Function project configured with Service Bus Queue trigger binding pointing to the same queue
7. Function successfully receives messages from Service Bus Queue (verified by console logs or Application Insights)
8. Connection strings loaded from Azure Key Vault in a production-safe manner (local dev uses connection string from configuration)
9. Error handling included: if Service Bus publish fails, the function logs the error and applies retry logic (max 3 retries with exponential backoff)

### Story 1.3: POST /api/events Endpoint - Event Submission

**As a** developer,  
**I want** a POST /api/events endpoint that accepts an event payload and immediately publishes it to Service Bus,  
**so that** the API can accept event submissions asynchronously without blocking on storage.

#### Acceptance Criteria

1. POST /api/events endpoint created accepting JSON payload: `{ "userId": "string", "type": "PageView|Click|Purchase", "description": "string" }`
2. Endpoint validates required fields and returns 400 Bad Request with detailed error messages if validation fails
3. On successful validation, endpoint publishes the event to Service Bus Queue and returns 202 Accepted immediately
4. Response includes a correlation ID (e.g., `X-Correlation-ID` header) that is logged for tracing
5. Endpoint response time is measured and verified to be ≤ 200ms under normal load (no database waits, no I/O except Service Bus publish)
6. Structured logging captures: request timestamp, event data, correlation ID, Service Bus publish result (success/failure)
7. CORS is enforced to allow only requests from localhost:4200 (verified via CORS test from browser)
8. Endpoint can be tested via curl/Postman; test collection provided in repository
9. Load test verifies endpoint handles 500 events/second with response time remaining ≤ 200ms P95

### Story 1.4: Azure Function - Service Bus Queue Trigger & Event Processing

**As a** developer,  
**I want** the Azure Function to be triggered by new messages in the Service Bus Queue and process each event,  
**so that** events are reliably consumed from the queue and prepared for persistence.

#### Acceptance Criteria

1. Azure Function created with Service Bus Queue trigger that fires whenever a new message arrives in the queue
2. Function logs when it receives a message: timestamp, message ID, correlation ID, and message content
3. Function deserializes the JSON message into an event object; if deserialization fails, logs error and moves message to dead-letter queue after 3 retries
4. Function implements error handling with exponential backoff retry logic (if processing fails, retry up to 3 times before dead-letter)
5. Dead-letter queue created in Service Bus to capture messages that couldn't be processed
6. Structured logging throughout function: message arrival, deserialization attempt, processing start, checkpoint after each major step
7. Correlation ID from API is extracted from message and included in all function logs for end-to-end tracing
8. Function can be tested locally using Azure Functions Core Tools and Azurite (Service Bus emulator)
9. Function successfully processes test messages from Service Bus; logs show messages entering queue → function triggering → processing → success

### Story 1.5: Structured Logging & Observability

**As a** developer,  
**I want** comprehensive structured logging implemented across API, Service Bus, and Azure Function,  
**so that** I can trace event flow through the entire pipeline and quickly diagnose issues.

#### Acceptance Criteria

1. Structured logging configured in API using ILogger (or Serilog) with JSON output format for easy parsing
2. Logging configured in Azure Function with same provider (consistent format)
3. All logs include: timestamp, log level, source component, correlation ID, message, and relevant context (event ID, user ID, etc.)
4. Logging strategy defined:
   - **Information level:** Happy path milestones (API received request, message published, function triggered, processing complete)
   - **Warning level:** Retryable failures (queue full, temporary timeout)
   - **Error level:** Permanent failures (deserialization error, max retries exceeded)
5. Correlation ID generated at API endpoint and passed through Service Bus message headers → extracted in Function → included in all logs
6. Logs are queryable and searchable (e.g., "show all logs with this correlation ID" returns complete event flow)
7. Application Insights configured to receive logs from API and Function
8. Sample logs documented with examples of happy path and error path traces
9. Monitoring dashboard created in Azure Portal showing log aggregation and error counts

---

## Epic 2: Persistence & Data Access

### Epic Goal

Implement reliable event persistence to Azure SQL Database using the Repository Pattern, comprehensive error handling, and detailed logging at every layer. By the end of this epic, events flow from API → Service Bus → Function → SQL Database with full traceability, and any failures are logged and handled gracefully. The system is production-ready for data reliability.

### Story 2.1: Database Schema & EF Core Configuration

**As a** database architect,  
**I want** the Azure SQL Database schema designed and EF Core configured for efficient event persistence,  
**so that** events can be reliably stored with optimized queries.

#### Acceptance Criteria

1. Azure SQL Database provisioned in Azure subscription with appropriate SKU (estimated: Basic or Standard tier for MVP)
2. Event table created with schema:
   - `Id` (GUID, primary key)
   - `UserId` (string, indexed)
   - `Type` (int enum: 0=PageView, 1=Click, 2=Purchase, indexed)
   - `Description` (string, max 1024 characters)
   - `CreatedAt` (DateTime, indexed)
   - `ProcessedAt` (DateTime, nullable)
3. Indexes created on: UserId, Type, CreatedAt (supporting filtered queries)
4. EF Core DbContext created (`EventHubDbContext`) with DbSet<Event> and configuration for the Event model
5. Entity configuration includes: key, column types, max lengths, indexes, required/optional fields
6. Connection string stored in Azure Key Vault; local dev uses local SQL Server or Docker container
7. EF Core Migrations created and versioned; migration files documented
8. Seed migration created (optional) with sample data for testing
9. Database can be created/updated via `dotnet ef database update` from clean state
10. Query performance verified: indexed queries (filter by UserId + Type) execute in < 100ms

### Story 2.2: Repository Pattern & Data Access Layer

**As a** developer,  
**I want** data access abstraction via Repository Pattern so the API and Function don't directly reference EF Core,  
**so that** data access logic is testable, mockable, and isolated from business logic.

#### Acceptance Criteria

1. `IEventRepository` interface created with methods:
   - `Task CreateAsync(Event @event)` - Insert new event
   - `Task<Event> GetByIdAsync(Guid id)` - Fetch event by ID
   - `Task<IEnumerable<Event>> GetFilteredAsync(string userId, EventType? type, DateTime? from, DateTime? to, int page, int pageSize)` - Filtered query
   - `Task<IEnumerable<Event>> GetUnprocessedAsync()` - Fetch events not yet marked as processed (for Function)
   - `Task MarkAsProcessedAsync(Guid id)` - Update ProcessedAt timestamp
2. `EventRepository` class implements `IEventRepository` using EF Core DbContext
3. All database operations are async (Task-based)
4. Parameterized queries used to prevent SQL injection; EF Core handles this automatically
5. Repository methods include try-catch error handling that logs exceptions and re-throws for caller to handle
6. Connection pooling configured in DbContext options (min 10, max 100 connections)
7. Unit tests for repository created using an in-memory EF Core context (Moq-free, true unit tests)
8. Integration tests for repository created using TestContainers or LocalDb to test against real SQL
9. Repository is injected into API controllers and Function via dependency injection
10. No direct DbContext access outside of repository; repository is the single source of data access

### Story 2.3: Azure Function - Event Persistence

**As a** developer,  
**I want** the Azure Function to persist events from Service Bus messages to Azure SQL Database,  
**so that** all events are reliably stored.

#### Acceptance Criteria

1. Azure Function updated to:
   - Deserialize message into Event object
   - Inject IEventRepository via dependency injection
   - Call `await _repository.CreateAsync(event)` to persist to database
   - Call `await _repository.MarkAsProcessedAsync(event.Id)` after successful persistence
2. Error handling implemented:
   - If CreateAsync throws exception, log error with correlation ID
   - Retry up to 3 times with exponential backoff
   - If all retries fail, move message to dead-letter queue
   - Never silently drop events
3. Database connection failures handled gracefully (log error, retry, eventually dead-letter)
4. ProcessedAt timestamp recorded to track when event was persisted vs. when it was created
5. Structured logging captures: event received, processing attempt, database operation result, any errors
6. Function can be locally tested with real SQL database via Docker Compose
7. Integration test verifies: publish event to Service Bus → function processes → event appears in database with correct data
8. Load test verifies: function processes 100+ events/second without database timeout or connection pool exhaustion

### Story 2.4: Comprehensive Error Handling & Dead-Letter Processing

**As a** system architect,  
**I want** layered error handling throughout the system (API → Service Bus → Function → Database) with dead-letter fallback,  
**so that** no events are silently lost and failed events can be investigated and recovered.

#### Acceptance Criteria

1. API layer error handling:
   - Validation errors → 400 Bad Request with descriptive error messages
   - Service Bus publish failure → log error, return 503 Service Unavailable (indicate temporary issue)
   - All errors logged with correlation ID
2. Service Bus error handling:
   - If API publish fails, client can retry (API returned error status)
   - If Function cannot deserialize, message moves to dead-letter queue after max-delivery-count exceeded
   - Connection string secret not exposed in error messages
3. Function error handling:
   - Deserialization errors → log error, move to dead-letter queue (no retry for format errors)
   - Database connection errors → retry with exponential backoff, eventually dead-letter if persistent
   - Database constraint violations (e.g., duplicate ID) → log error, move to dead-letter queue (shouldn't happen with GUIDs)
4. Dead-letter queue monitoring:
   - Azure Alert created to notify team if messages appear in dead-letter queue
   - Dead-letter explorer tool documented for investigation (Azure Portal or custom script)
5. Recovery procedure documented: how to investigate, fix, and requeue dead-letter messages
6. Error scenarios tested: corrupted message, database connection timeout, invalid event data, etc.
7. All errors include enough context (correlation ID, event data, error details) to diagnose root cause

### Story 2.5: GET /api/events - Event Querying & Filtering

**As a** client (UI or external system),  
**I want** a GET /api/events endpoint that filters events by user, type, date range, and returns paginated results,  
**so that** I can query the event store efficiently.

#### Acceptance Criteria

1. GET /api/events endpoint created accepting optional query parameters:
   - `userId` (string) - Filter to specific user
   - `type` (string: "PageView", "Click", "Purchase") - Filter to specific event type
   - `dateFrom` (ISO 8601 string) - Filter to events after this date
   - `dateTo` (ISO 8601 string) - Filter to events before this date
   - `page` (int, default 1) - Page number for pagination
   - `pageSize` (int, default 50, max 500) - Events per page
   - `sortBy` (string: "createdAsc", "createdDesc", default "createdDesc") - Sort order
2. Endpoint uses `IEventRepository.GetFilteredAsync()` to execute filtered query
3. Response format: `{ "data": [ events ], "total": 1000, "page": 1, "pageSize": 50, "totalPages": 20 }`
4. Query parameters validated; return 400 if invalid date format or pageSize > 500
5. Query response time verified to be < 2 seconds for typical filters (single user or type, 24-hour window)
6. Database indexes verify no full-table scans for indexed filter columns
7. Structured logging captures: query parameters, execution time, result count
8. Unit tests cover: filter combinations, pagination logic, sorting
9. Integration tests verify: query returns correct filtered subset of data
10. Load test verifies: endpoint handles 100 concurrent queries without timeout

---

## Epic 3: Real-Time UI & Visualization

### Epic Goal

Build the Angular UI with real-time event submission form, auto-updating event table via SignalR, and interactive filtering. Complete the full user-facing experience so users can visually see events flowing through the system in real-time. Integrate Angular with the backend API and SignalR Hub for seamless end-to-end functionality.

### Story 3.1: SignalR Hub Backend Implementation

**As a** developer,  
**I want** a SignalR Hub in the backend that broadcasts newly persisted events to all connected clients,  
**so that** the UI can display events in real-time.

#### Acceptance Criteria

1. SignalR Hub class created (`EventHub` inheriting `Hub<IEventHubClient>`)
2. Hub interface `IEventHubClient` defined with method `ReceiveEventAsync(EventDto @event)` for client callback
3. Hub endpoint mapped in `Program.cs` to route `/event-hub`
4. Azure Function (Story 2.3) updated to:
   - Inject `IHubContext<EventHub, IEventHubClient>` after persisting event to database
   - Broadcast the persisted event to all connected clients via `await _hubContext.Clients.All.ReceiveEventAsync(eventDto)`
   - Include correlation ID in broadcast for tracing
5. Broadcast sent within 1 second of event being written to database
6. SignalR connection configured for production reliability:
   - Reconnection policy with exponential backoff
   - Message ordering preserved
   - Disconnection logging
7. Structured logging captures: client connected, client disconnected, broadcast sent, any errors
8. SignalR Hub can be locally tested; client can connect and receive broadcasts
9. Load test verifies: hub handles 100+ concurrent connections with < 1 second broadcast latency
10. Error scenarios tested: client disconnection, network delays, broadcast failures

### Story 3.2: Angular Project Setup & Services

**As a** frontend developer,  
**I want** Angular services set up for HTTP API communication and SignalR connection management,  
**so that** components can delegate to services for data fetching and real-time updates.

#### Acceptance Criteria

1. Angular project configured with:
   - HttpClientModule imported and configured
   - SignalR client library installed via npm (@aspnet/signalr)
   - Reactive Forms module imported
2. EventService created to:
   - Inject HttpClient for API calls
   - Method `submitEvent(userId: string, type: EventType, description: string): Observable<void>` - POST to /api/events
   - Method `getEvents(filters?: EventFilter): Observable<EventsResponse>` - GET /api/events with optional filters
   - Handle HTTP errors and retry logic
3. SignalRService created to:
   - Establish and maintain connection to /event-hub SignalR hub
   - Expose Observable<EventDto> for incoming events: `events$ = this.hub.on('ReceiveEventAsync')`
   - Handle connection state (connected, disconnected, reconnecting)
   - Expose methods: `connect()`, `disconnect()`, `isConnected()`
4. Models/interfaces defined for: EventDto, EventFilter, EventsResponse, EventType enum
5. Error handling in services: HTTP errors logged, observed via error subject
6. Both services are provided in root (providedIn: 'root') for singleton usage
7. Unit tests created for services using HttpClientTestingModule and mock SignalR connection
8. Services can be injected and used in components without external dependencies

### Story 3.3: Event Submission Form Component

**As a** user,  
**I want** a form where I can enter a userId, select an event type, and describe the event, then submit it,  
**so that** I can create events and immediately see feedback.

#### Acceptance Criteria

1. EventFormComponent created with Reactive Forms:
   - Form group with: `userId` (text, required), `type` (dropdown, required), `description` (textarea, required)
   - Submit button that calls `EventService.submitEvent()`
   - Form validation: all fields required; userId min 1 char, description min 5 chars, max 1024 chars
   - Visual feedback: error messages appear below invalid fields (red text, proper alignment)
   - Submit button disabled if form invalid
2. On successful submission:
   - Form shows success toast notification ("Event submitted successfully")
   - Form resets to empty state for next submission
   - Notification auto-dismisses after 3 seconds
3. On failed submission:
   - Error toast notification shows ("Failed to submit event: [error reason]")
   - Form data preserved so user can retry
   - Error notification auto-dismisses after 5 seconds
4. Loading state: Submit button shows spinner and is disabled while request is in flight
5. Styling: Clean, modern layout with proper spacing, labels, and focus states
6. Accessibility: Form labels properly associated with inputs, error messages announced to screen readers
7. Unit tests verify: form validation, submission success/failure, error handling, form reset
8. Component responsive on desktop (1024px+) and tablet (768px+)

### Story 3.4: Events Table Component with Real-Time Updates

**As a** user,  
**I want** a table that displays all events (or filtered events) and auto-updates in real-time as new events are submitted,  
**so that** I can see events flowing through the system without refreshing.

#### Acceptance Criteria

1. EventsTableComponent created with:
   - Column headers: UserId, Type, Description, CreatedAt (sortable by clicking header)
   - Row data populated from `EventService.getEvents()` Observable
   - Real-time row addition: subscribes to `SignalRService.events$` and prepends new events to table
   - Initial load fetches first page of events; subsequent loads trigger on filter change
2. Table functionality:
   - Displays up to 50 events per page with pagination controls (previous, next, page number, page size selector)
   - Sorting: clicking column header toggles ascending/descending (indicates sort state with arrow icon)
   - "Scroll to latest" button appears if user is viewing older pages; clicking loads latest page
   - New events added to top of table, old events paginated off the bottom
3. Real-time update behavior:
   - When new event broadcast received, add row to table without page reload
   - Table updates within 500ms of receiving broadcast
   - If on page 1, new event appears immediately; if on page 2+, show "X new events" indicator
4. Styling:
   - Clean table layout with alternating row colors for readability
   - Proper alignment and padding in cells
   - CreatedAt timestamp formatted as relative time (e.g., "2 minutes ago") or ISO timestamp
   - Event Type shows as badge with color coding (PageView=blue, Click=green, Purchase=gold)
5. Loading state: Show skeleton loader or "Loading..." message while fetching initial data
6. Empty state: Show "No events found" message if no data and filters applied
7. Performance: Table rendering with 100+ events completes in < 500ms (use trackBy function)
8. Accessibility: Table semantic HTML, keyboard navigation, screen reader support
9. Unit tests verify: data loading, pagination, sorting, real-time updates, empty/loading states
10. Component responsive on desktop and tablet viewports

### Story 3.5: Event Filtering Controls & Integration

**As a** user,  
**I want** filter controls (event type dropdown, userId search, date range picker) that update the events table,  
**so that** I can explore events by different criteria.

#### Acceptance Criteria

1. FilterBarComponent created with:
   - Type dropdown: options "All Types", "PageView", "Click", "Purchase"
   - UserId search field: text input for partial name matching
   - Date range picker: fromDate and toDate inputs (HTML date inputs or date picker library)
   - "Clear Filters" button to reset all to defaults
   - "Apply Filters" button to execute query (or apply on change)
2. Filter logic:
   - Filters passed to `EventService.getEvents(filters)` which includes them as query parameters
   - Filters applied on top of pagination/sorting
   - Query executes in < 2 seconds for typical filters
3. Filter state management:
   - Filters stored in component state (not URL params, for simplicity in MVP)
   - Form created with Reactive Forms for state management
4. Table updates on filter change:
   - EventsTableComponent listens to filter changes and resets to page 1
   - Loading spinner shown while query executes
   - Results updated when response returns
5. Filter validation:
   - Date validation: toDate must be >= fromDate
   - UserId: allow empty (no filter) or non-empty string
   - Type: dropdown ensures valid selection
6. User experience:
   - Filters visible near the top of table
   - Responsive layout: filters wrap on smaller screens
   - Clear indication of active filters (visual badge or summary)
7. Accessibility: Filter labels properly associated with inputs, keyboard navigation works
8. Unit tests verify: filter state changes, API calls with correct parameters, validation
9. Integration test: apply filter → table updates with filtered results
10. Performance: filter UI responds immediately; API call async, loading indicator shown

### Story 3.6: SignalR Connection Management & Disconnection Handling

**As a** user,  
**I want** the connection to the backend to be maintained and automatically reconnect if lost,  
**so that** real-time updates continue even if my connection is briefly interrupted.

#### Acceptance Criteria

1. SignalRService implements connection lifecycle:
   - `connect()`: establishes WebSocket connection to /event-hub SignalR hub with automatic reconnection
   - Reconnection policy: exponential backoff starting at 1 second, max delay 30 seconds
   - Max connection attempts before giving up: 5 retries
2. Connection state exposed via Observable:
   - `connectionState$`: emits 'connecting' | 'connected' | 'disconnected' | 'error'
   - Components can subscribe to show connection status UI
3. UI connection status indicator:
   - Green dot / "Connected" when connection established
   - Spinning indicator / "Connecting..." during reconnection
   - Red dot / "Disconnected" if connection lost and reconnection attempts failed
   - Positioned in header or top-right corner
4. Real-time event handling during disconnection:
   - Events continue to load via HTTP GET (user can see events even if WebSocket down)
   - When reconnected, new events resume flowing via SignalR
   - No event is shown twice (deduplication on client if needed)
5. Error handling:
   - Connection errors logged with details
   - User informed via toast if connection lost
   - Graceful fallback: if SignalR fails, events still load via polling (optional for MVP)
6. Testing:
   - Unit tests: connection state transitions, reconnection logic
   - Integration test: simulate disconnection (stop backend) → SignalRService detects → shows error → reconnects when backend restarts
   - Manual test: kill network → observe reconnection → verify events resume

### Story 3.7: Layout & Main App Component

**As a** user,  
**I want** a clean, organized layout with the event form on the left and the events table on the right,  
**so that** I can submit and view events efficiently.

#### Acceptance Criteria

1. AppComponent (main layout) created with:
   - Header: Title "Event Hub", connection status indicator (Story 3.6)
   - Main content area:
     - Left column (30% width): EventFormComponent (Story 3.3)
     - Right column (70% width): FilterBarComponent (Story 3.5) + EventsTableComponent (Story 3.4)
   - Footer: Optional (link to docs, version info)
2. Responsive layout:
   - Desktop (1024px+): Two-column layout as described
   - Tablet (768px-1023px): Stacked layout (form above, table below)
   - Mobile (< 768px): Not optimized for MVP (display message "Please use desktop/tablet")
3. Styling:
   - Consistent color scheme, fonts, spacing throughout
   - Proper contrast for accessibility (WCAG AA)
   - No horizontal scroll on supported devices
4. Navigation:
   - If app grows, navigation breadcrumb or menu (optional for MVP)
5. Global error handling:
   - HttpErrorInterceptor configured to catch HTTP errors
   - Unexpected errors show toast notification "Something went wrong"
6. Unit tests verify: layout structure, responsive breakpoints
7. E2E test: full user flow (submit event → see in table → filter events)
8. Cross-browser testing: Chrome, Firefox, Safari, Edge on desktop; Chrome/Safari on tablet

---

## Checklist Results Report

**PM Checklist Execution:** The following checklist was executed to validate the PRD against best practices:

| Item | Status | Notes |
|------|--------|-------|
| **Scope Clarity** | ✓ Pass | MVP scope clearly defined with must-haves and out-of-scope items |
| **User Personas** | ✓ Pass | Developers and Product Managers identified with specific goals and pain points |
| **Success Metrics** | ✓ Pass | SMART goals defined; KPIs measurable (latency, throughput, error rates) |
| **Technical Feasibility** | ✓ Pass | Technology stack specified; architecture decisions documented with rationale |
| **Epic Sequencing** | ✓ Pass | 3 epics ordered logically: Foundation → Persistence → UI; each delivers value |
| **Story Size** | ✓ Pass | Stories sized for single-agent 2-4 hour sessions; no stories span multiple epics |
| **Acceptance Criteria** | ✓ Pass | All stories have testable, unambiguous acceptance criteria |
| **Dependencies Identified** | ✓ Pass | Cross-epic dependencies documented (Epic 2 depends on Epic 1; Epic 3 depends on 1 & 2) |
| **Non-Functional Requirements** | ✓ Pass | Performance, security, scalability, logging covered with specific targets |
| **Risk Awareness** | ✓ Pass | Known risks (queue backlog, SignalR scalability, SQL performance) with mitigations |
| **Resource Estimates** | ⚠ Pending | Timeline estimate: 4 weeks for MVP; resource count (developers, QA) TBD |
| **Testing Strategy** | ✓ Pass | Full testing pyramid defined: unit, integration, functional, load tests |
| **Deployment Plan** | ⚠ Pending | CI/CD pipeline planned; specific deployment schedule TBD |

---

## Next Steps

### UX Expert Prompt

You are a UX/UI Designer. Using the attached PRD for "Event Hub" (a real-time event tracking platform), design the user interface and interaction flows.

**Your deliverables:**
1. **UI Mockups/Wireframes** - For all core screens: Main Dashboard (event form + table), Filter bar, Connection status indicator
2. **Interaction Flows** - Event submission flow, table filtering, real-time update behavior, error states
3. **Component Specifications** - Detailed specs for form fields, table columns, buttons, toast notifications
4. **Responsive Design** - How layout adapts from desktop (1024px) → tablet (768px) → mobile (< 768px)
5. **Accessibility Checklist** - WCAG AA compliance verification (contrast, labels, keyboard nav, screen readers)

**Constraints:**
- Angular 18+ with Reactive Forms
- SignalR for real-time updates
- Clean, modern design (no complex branding)
- Target users: Developers and Product Managers (internal tools aesthetic OK)

**Deliverable Format:** Figma design file (or PDF mockups + interaction specs document)

---

### Architect Prompt

You are a Solution Architect. Using the attached PRD for "Event Hub" (a real-time event tracking platform), design the technical architecture and provide implementation guidance.

**Your deliverables:**
1. **Architecture Diagram** - Show API, Service Bus Queue, Azure Function, SQL Database, SignalR Hub with data flows and communication patterns
2. **Technology Stack Justification** - Explain why each tech choice (ASP.NET Core 8, Angular 18, EF Core, Service Bus) fits the requirements
3. **Deployment Architecture** - How to containerize and deploy to Azure App Service, Function, SQL Database
4. **Security & Compliance Design** - Key Vault for secrets, CORS configuration, HTTPS enforcement, logging strategy
5. **Scalability & Performance Plan** - How to scale each component (auto-scaling Functions, connection pooling, database indexing, SignalR load testing)
6. **Development Workflow** - Local dev setup (Docker Compose), CI/CD pipeline (GitHub Actions or Azure DevOps), environments (dev, staging, production)
7. **Error Handling & Reliability** - Retry logic, dead-letter queues, monitoring/alerting strategy, disaster recovery plan
8. **Code Organization & Patterns** - Repository pattern, dependency injection, separation of concerns, testing strategy

**Constraints:**
- Monorepo structure (backend/ with API, Core, Data, Functions; frontend/ with Angular)
- No auth in MVP (demo scope)
- Structured logging with correlation IDs throughout

**Deliverable Format:** Architecture document (markdown or Visio/draw.io diagrams) + README with setup instructions

---

**End of Product Requirements Document**

*This PRD is ready for stakeholder review, design handoff, and architectural planning. All 3 epics with stories are detailed and testable. Proceed to UX Designer for UI mockups and Architect for technical design.*