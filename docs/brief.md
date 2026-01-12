# Project Brief: Real-Time Event Hub Platform

**Date:** January 12, 2026  
**Status:** Draft - Ready for Review & Refinement  
**Project Lead:** Business Analyst (Mary)

---

## Executive Summary

**Event Hub** is a real-time event collection and visualization platform that enables applications to capture, process, and display user interactions (page views, clicks, purchases) with minimal latency. The system provides immediate visibility into user behavior through a responsive Angular UI, while maintaining asynchronous processing to ensure API responsiveness and reliable event persistence.

**Core Problem:** Applications need to track and visualize user events in real-time without blocking request processing or sacrificing database write performance.

**Target Market:** SaaS platforms, e-commerce, analytics dashboards, and any application requiring real-time user behavior tracking and visualization.

**Key Value Proposition:**
- **Asynchronous Processing:** 202 Accepted responses ensure API responsiveness
- **Real-Time Visualization:** SignalR Hub delivers instant updates to connected clients
- **Scalable Architecture:** Azure Service Bus and Functions decouple processing from API
- **Reliable Event Persistence:** Structured error handling across all layers ensures no events are lost

---

## Problem Statement

### Current State
Applications struggle with the trade-off between:
1. **Synchronous Event Storage** - Blocks API responses, reduces throughput, poor UX
2. **Basic Event Analytics** - Historical reports only, no real-time visibility
3. **Monolithic Processing** - Event handling tightly coupled to API, limits scaling
4. **Manual Event Correlation** - Difficult to filter/analyze events across multiple users and event types

### Impact
- **User Experience:** Slower API response times when event storage is synchronous
- **Analytics Gap:** 5-30 minute delays in event visibility (batch processing), reducing actionability
- **Operational Burden:** Debugging user behavior issues is slow (post-analysis) rather than real-time observation
- **Scalability:** Single API instance cannot efficiently handle high event volumes

### Why Existing Solutions Fall Short
- **Event Grid/Service Bus (DB Direct):** Adds complexity without real-time frontend visibility
- **Custom WebSocket Solutions:** Requires reinventing reliable messaging and processing patterns
- **Basic SQL Queries:** Cannot handle filtered, real-time queries at scale
- **Third-party Analytics:** Often too expensive, inflexible, or introduce vendor lock-in

### Urgency
Real-time event tracking is increasingly expected in modern applications. Competitors with real-time behavior analytics gain faster iteration cycles and better user insights.

---

## Proposed Solution

### Core Concept
A **cloud-native, asynchronous event pipeline** that:
1. Accepts events via REST API (returns 202 immediately)
2. Queues events in Azure Service Bus for reliable delivery
3. Processes events via Azure Functions (scales independently)
4. Persists to Azure SQL with structured logging
5. Broadcasts to connected clients via SignalR Hub for real-time UI updates

### Key Differentiators
- **Decoupled Processing:** API and storage are independent; scaling one doesn't affect the other
- **Guaranteed Delivery:** Service Bus ensures messages aren't lost during API downtime or function delays
- **Real-Time Frontend:** SignalR Hub provides immediate UI updates without polling
- **Developer-Friendly:** Reactive Forms + structured logging make debugging straightforward
- **Cost Optimized:** Pay-per-message Service Bus model scales with demand

### Why This Solution Succeeds
- **Respects API SLAs:** 202 responses mean the API is never blocked by storage
- **Handles Spikes:** Service Bus queues absorb traffic spikes; functions process at their own pace
- **Provides Visibility:** Real-time SignalR updates give instant feedback during development and monitoring
- **Operational Clarity:** Structured logging at each layer enables quick root-cause analysis
- **Azure-Native:** Leverages managed services, reducing operational overhead

### High-Level Vision
A robust, production-grade event tracking system that becomes the standard way applications capture and visualize user behavior. Future iterations could add:
- Advanced filtering/querying (full-text search, time-range queries)
- User journey visualization
- Anomaly detection
- Custom event schemas
- Event replay/debugging

---

## Target Users

### Primary User Segment: Application Developers

**Profile:**
- Building SaaS or web applications requiring user behavior tracking
- Responsible for API design, backend services, and database architecture
- Work in cross-functional teams (product, design, QA)
- Need to iterate quickly based on user behavior insights

**Current Behaviors & Pain Points:**
- Spend time implementing ad-hoc event tracking (often inconsistent)
- Lack real-time visibility into user actions
- Cannot quickly answer product questions ("How many users clicked the checkout button?")
- Often defer event tracking to later phases due to complexity

**Goals They're Trying to Achieve:**
- Build high-performance APIs that respond quickly
- Capture detailed user interaction data without complexity
- Gain immediate insights into user behavior for rapid iteration
- Scale event processing without scaling the primary API

### Secondary User Segment: Product Managers & Analysts

**Profile:**
- Make product decisions based on user behavior data
- Need to understand user journeys and feature adoption
- Require on-demand filtering and querying of events
- Work asynchronously from engineering teams

**Current Behaviors & Pain Points:**
- Wait for nightly batch reports to analyze user behavior
- Cannot slice events by user, event type, or time without engineering support
- Miss opportunities to detect issues in real-time
- Often work with incomplete or delayed data

**Goals They're Trying to Achieve:**
- Get fast answers to product questions
- Monitor feature adoption and user engagement in real-time
- Identify user friction points quickly
- Make data-driven decisions without waiting for reports

---

## Goals & Success Metrics

### Business Objectives
- **Enable Rapid Product Iteration:** Product teams can answer behavior questions within minutes, not hours
- **Reduce Event Processing Latency:** Events visible in UI within < 5 seconds of user action
- **Demonstrate Technology Excellence:** Showcase modern cloud architecture (Azure Services, async patterns, real-time messaging)
- **Establish Scalable Foundation:** System handles 1,000+ events/second without API degradation

### User Success Metrics
- **Developer Satisfaction:** > 80% of developers report event tracking is "easy to implement"
- **Data Freshness:** 95% of events visible in UI within 5 seconds
- **Zero Data Loss:** 100% event delivery (no messages lost in queue or processing)
- **Query Flexibility:** Developers can filter by user, event type, and date range in <2 seconds

### Key Performance Indicators (KPIs)
- **API Response Time (P95):** ≤ 200ms for POST /api/events (unaffected by storage latency)
- **Event Processing Latency (P99):** ≤ 5 seconds from API POST to SignalR broadcast
- **Queue Depth:** Stays < 100 messages under normal load (functions processing in real-time)
- **Function Error Rate:** < 0.1% (robust error handling across layers)
- **Database Write Throughput:** ≥ 500 events/second sustained
- **Concurrent SignalR Connections:** ≥ 100 simultaneous clients without performance degradation
- **Uptime:** 99.5% availability (Azure managed services SLA)

---

## MVP Scope

### Core Features (Must Have)

- **Event Submission API**
  - POST /api/events endpoint accepting event payload
  - Returns 202 Accepted immediately
  - Publishes to Service Bus Queue asynchronously
  - Validates required fields (UserId, Type, Description)

- **Asynchronous Event Processing**
  - Azure Function triggered by Service Bus Queue messages
  - Retrieves event data and persists to Azure SQL
  - Includes structured logging at each checkpoint
  - Implements error handling with dead-letter queue fallback

- **Event Persistence**
  - Azure SQL Database with Event table
  - Repository pattern with abstraction over EF Core
  - Indexes on UserId, Type, CreatedAt for query performance
  - Includes audit logging (created timestamp, processing timestamp)

- **Real-Time Visualization**
  - Angular 18+ UI with Reactive Forms for event input
  - SignalR Hub connection for real-time updates
  - Events table displaying live incoming events
  - Auto-refresh without page reload

- **Event Filtering**
  - GET /api/events?type=Click&userId=user123 endpoint
  - Filter by event type, user ID, and date range
  - Returns paginated results with sorting
  - Response time < 2 seconds for typical queries

- **Structured Logging**
  - ILogger integration across API, Service Bus handler, Function, and Repository layers
  - Log level: Information for happy path, Warning/Error for anomalies
  - Includes correlation IDs for tracing event through pipeline

### Out of Scope for MVP

- **Advanced Analytics:** Aggregations, funnel analysis, cohort analysis (Phase 2)
- **User Authentication/Authorization:** No auth implemented (demo scope)
- **Custom Event Schemas:** Fixed Event model only
- **Event Replay/Debugging:** No historical event adjustment or replay
- **Performance Tuning Dashboard:** No dedicated admin console
- **Bulk Event Import:** Single-event submission only
- **Event Enrichment:** No additional data lookup or transformation
- **Multi-tenant Support:** Single tenant/application scope
- **Mobile Platforms:** Web UI only (Angular)

### MVP Success Criteria

**Functional:**
- All 5 core features implemented and working
- Events submitted via UI appear in table within 5 seconds
- Filtering by type and userId works correctly
- No events are lost between API submission and SQL persistence

**Non-Functional:**
- API response time for POST stays ≤ 200ms regardless of event volume
- Azure Function processes 95% of queued messages within 2 seconds
- SignalR broadcasts reach clients within 1 second of Function completion
- System handles 500 events/second sustained load
- Structured logging captures all key milestones

**User-Facing:**
- Angular UI is responsive and easy to use
- Event submission form has clear validation feedback
- Table updates in real-time without user action
- Filtering is intuitive and returns results quickly

---

## Post-MVP Vision

### Phase 2 Features

**Advanced Querying:**
- Full-text search on Description field
- Date range queries with preset filters (Last 1 hour, Last 24 hours, etc.)
- Multi-field filtering (Type AND UserId AND DateRange)
- Save custom filters as favorites

**Enhanced Visualization:**
- Event timeline chart showing volume over time
- User journey visualization (flow from event to event)
- Event heatmap (which types are most common)
- Export events to CSV/JSON

**Real-Time Alerting:**
- Alert on event type anomalies (e.g., Purchase events drop below baseline)
- Notify on high-frequency users or suspicious patterns
- Custom alert rules (user-defined thresholds)

**Admin Console:**
- Monitor Service Bus queue depth and lag
- View Function execution metrics (success rate, duration)
- Database storage usage and query performance
- API request patterns and latency

### Long-Term Vision (Year 2+)

**Multi-Tenant SaaS Platform:**
- Support multiple organizations/applications
- Tenant-specific dashboards and data isolation
- Shared infrastructure with isolated data

**AI/ML Integration:**
- Anomaly detection (automated alerts for unusual patterns)
- User segmentation based on behavior
- Predictive churn/engagement scoring
- Natural language querying ("Show me all checkout abandons in the last week")

**Developer Experience Enhancements:**
- SDKs in multiple languages (Python, Node.js, Java)
- Event schema management (custom fields, validation)
- Batch event ingestion API
- Webhook support for external systems

**Compliance & Enterprise:**
- GDPR/CCPA compliance (data retention, user deletion)
- Role-based access control (RBAC)
- Audit trail for all operations
- SOC 2 certification

### Expansion Opportunities

- **Industry-Specific Solutions:** Pre-built dashboards for e-commerce, SaaS, fintech
- **Integration Marketplace:** Connect to data warehouses, BI tools, CRMs
- **Event Enrichment Services:** Enrich events with IP geolocation, device info, customer data
- **Professional Services:** Help teams design custom event schemas and dashboards

---

## Technical Considerations

### Platform Requirements

- **Target Platforms:** Web (browsers on Windows, macOS, Linux)
- **Browser/OS Support:**
  - Chrome, Firefox, Safari, Edge (latest 2 versions)
  - Windows 10+, macOS 10.15+, Linux (Ubuntu 20.04+)
- **Performance Requirements:**
  - API POST response time: ≤ 200ms (P95)
  - Event visibility in UI: ≤ 5 seconds (P99)
  - Page load time: ≤ 3 seconds
  - Table rendering: ≤ 500ms for 100 events

### Technology Preferences

- **Frontend:**
  - **Framework:** Angular 18+ (latest LTS)
  - **Forms:** Reactive Forms (not Template-driven)
  - **Real-time:** SignalR for WebSocket communication
  - **Styling:** CSS/SCSS (no specific framework mandated)
  - **Build Tool:** Angular CLI with webpack

- **Backend:**
  - **API Framework:** ASP.NET Core 8 Web API
  - **Runtime:** .NET 8 (latest LTS)
  - **Async Messaging:** Azure Service Bus Queue
  - **ORM:** Entity Framework Core 8
  - **Dependency Injection:** Built-in ASP.NET Core DI
  - **Hosting:** Azure App Service (containerized recommended)

- **Database:**
  - **Primary:** Azure SQL Database (SQL Server compatible)
  - **Connection:** EF Core with connection pooling
  - **Backup:** Automated Azure SQL backups (7-day retention minimum)
  - **Geo-Redundancy:** Geo-redundant backups enabled

- **Infrastructure:**
  - **Messaging:** Azure Service Bus Queue (not Event Hub, not Event Grid)
  - **Serverless Processing:** Azure Functions (Service Bus Queue trigger)
  - **Real-Time Communication:** SignalR Service or self-hosted SignalR Hub
  - **Deployment:** Azure App Service (Docker containers recommended)
  - **CORS:** Configure for localhost:4200 (development)

### Architecture Considerations

- **Repository Pattern:**
  - Abstract repository interface (IEventRepository)
  - EF Core implementation with DbContext
  - Decouple data access from business logic

- **Service Architecture:**
  - API Layer: REST controllers only (no business logic)
  - Service Layer: Event processing, validation, orchestration
  - Repository Layer: Data access abstraction
  - Azure Function: Standalone processing, independent scaling

- **Integration Requirements:**
  - Service Bus Queue connection strings from Azure
  - SignalR Hub endpoint discovery
  - SQL connection string with encryption
  - Structured logging to ILogger

- **Security/Compliance:**
  - **No Authentication (MVP):** Demo scope only
  - **Secrets Management:** Azure Key Vault for connection strings (production)
  - **CORS:** Restrict to localhost:4200 (development), production domain (production)
  - **HTTPS:** Enforce TLS 1.2+ for all API traffic
  - **Data Privacy:** No sensitive user data stored; events are behavioral only
  - **Logging:** Sanitize logs to prevent accidental data leakage

---

## Constraints & Assumptions

### Constraints

- **Database:** Must use Azure SQL Database (not Cosmos DB, not Table Storage)
- **Messaging:** Must use Azure Service Bus Queue (not Event Hub, not Event Grid)
- **API Pattern:** Must return 202 Accepted for asynchronous processing (not 200 OK)
- **Data Access:** Must use Repository Pattern abstracting EF Core
- **Frontend Forms:** Must use Angular Reactive Forms (not Template-driven)
- **Authentication:** No auth mechanism in scope (demo only)
- **Error Handling:** Must implement layered error handling (API → Service Bus → Function → DB)
- **Logging:** Must use structured ILogger throughout all layers
- **CORS:** Development CORS limited to localhost:4200

### Key Assumptions

- **Azure Subscription:** Team has active Azure subscription with sufficient quota
- **Development Environment:** Developers have .NET 8 SDK, Node.js 18+, Visual Studio/VSCode installed
- **Network Connectivity:** Stable internet for Azure Service Bus and SQL Database
- **Event Volume:** MVP will handle 1,000+ events/second (not necessarily tested)
- **User Load:** Concurrent SignalR connections estimated at < 100 simultaneous users
- **Data Retention:** Events retained indefinitely (or TBD in Phase 2)
- **Latency Acceptable:** 5-second event visibility is acceptable (real-time but not sub-second)
- **No Historical Compliance:** No GDPR/CCPA requirements for MVP
- **Team Capability:** Team has experience with Azure services, ASP.NET Core, and Angular

---

## Risks & Open Questions

### Key Risks

- **Service Bus Queue Backlog:** If Azure Function processing is too slow, queue depth grows, increasing memory/cost. *Mitigation:* Monitor queue depth, auto-scale functions, alert on > 1000 messages.

- **SignalR Hub Scalability:** Self-hosted SignalR may struggle with 100+ concurrent connections. *Mitigation:* Test with load testing, consider Azure SignalR Service for production.

- **Azure SQL Performance:** Unindexed queries or heavy writes could cause slowdowns. *Mitigation:* Index UserId, Type, CreatedAt columns; use connection pooling; monitor DTU usage.

- **Real-Time Update Storms:** Large spikes of events could overwhelm SignalR broadcast. *Mitigation:* Batch broadcasts every 500ms, implement client-side debouncing on table updates.

- **Development Cost Creep:** Azure services incur costs even in non-production. *Mitigation:* Use Azure Cosmos DB Emulator or local Function runtime for local dev; only run cloud infrastructure during active development.

- **Eventual Consistency Issues:** Events might appear in SignalR before hitting the database (rare race condition). *Mitigation:* Add correlation IDs for tracing; log any mismatches; accept eventual consistency in UI.

### Open Questions

- **Event Volume in Production:** What's the realistic sustained event rate? (Determines Service Bus tier, Function scale, SQL DTU)
- **Retention Policy:** How long should events be kept? (Affects storage costs and query performance)
- **SignalR Deployment:** Will we use Azure SignalR Service or self-host? (Cost/complexity trade-off)
- **Multi-User Isolation:** Should different users only see their own events, or all events? (Affects query design and SQL indexes)
- **Function Timeout:** What's the maximum acceptable time for event processing? (Determines retry/dead-letter strategy)
- **Disaster Recovery:** What's the RTO/RPO for data loss? (Affects backup strategy)
- **Load Testing Baseline:** When should we run load tests? (Before or after MVP?)
- **Monitoring & Alerting:** Which metrics are most critical to monitor in production?

### Areas Needing Further Research

- **Azure Service Bus Queue vs. Topic/Subscription:** Is Queue sufficient, or do we need Topic for future multi-consumer scenarios?
- **SignalR Service vs. Self-Hosted:** Cost-benefit analysis for production at scale
- **EF Core Performance Tuning:** Best practices for bulk inserts and query optimization
- **Azure SQL Scaling:** When to upgrade from Basic to Standard tier; cost implications
- **Angular 18 Best Practices:** Reactive Forms patterns, performance optimization, testing strategies
- **CI/CD Pipeline:** GitHub Actions vs. Azure DevOps for automated deployment
- **Containerization Strategy:** Dockerfile and container registry options (Azure Container Registry)

---

## Next Steps

### Immediate Actions (This Week)
1. **Validate Assumptions:** Confirm team has Azure subscription, correct software versions, access to required services
2. **Create Azure Resources:** Set up Resource Group, Service Bus Queue, SQL Database, Function App
3. **Scaffold Projects:** Generate Angular project and ASP.NET Core API using CLI tools
4. **Design Database Schema:** Finalize Event table structure, indexes, and EF Core model

### Development Phases (2-4 Weeks)
1. **Week 1:** API and Service Bus integration, basic Function trigger
2. **Week 2:** Database persistence, Repository pattern, error handling
3. **Week 3:** SignalR Hub, Angular UI, real-time updates
4. **Week 4:** Testing, load testing, deployment to Azure App Service

### Validation & Launch
- Load testing: 500 events/second sustained
- Manual UAT: Event submission, filtering, real-time updates
- Staging deployment to Azure
- Production deployment with monitoring

---

## Appendices

### A. Event Model Definition

```csharp
public class Event 
{
    public Guid Id { get; set; }
    public string UserId { get; set; }
    public EventType Type { get; set; } // PageView, Click, Purchase
    public string Description { get; set; }
    public DateTime CreatedAt { get; set; }
}

public enum EventType
{
    PageView = 0,
    Click = 1,
    Purchase = 2
}
```

### B. Required API Endpoints

| Endpoint | Method | Request | Response | Notes |
|----------|--------|---------|----------|-------|
| `/api/events` | POST | Event payload (UserId, Type, Description) | 202 Accepted | Async processing; publishes to Service Bus |
| `/api/events` | GET | Query: type, userId, dateFrom, dateTo | 200 OK + Event[] | Filtered list with pagination |

### C. User Flow Diagram

```
[User submits event via Angular form]
    ↓
[API POST /api/events - returns 202 Accepted]
    ↓
[API publishes to Service Bus Queue]
    ↓
[Azure Function triggered by queue message]
    ↓
[Function persists event to Azure SQL]
    ↓
[SignalR Hub broadcasts to all connected clients]
    ↓
[Angular UI updates event table in real-time]
```

### D. Technology Stack Summary

| Layer | Technology | Version |
|-------|-----------|---------|
| Frontend | Angular | 18+ LTS |
| Frontend Forms | Reactive Forms | (Angular native) |
| Real-Time | SignalR | .NET 8 compatible |
| Backend API | ASP.NET Core | 8 LTS |
| Messaging | Azure Service Bus Queue | (Managed) |
| Functions | Azure Functions | (Managed) |
| Database | Azure SQL Database | (Managed) |
| ORM | Entity Framework Core | 8 |
| Logging | ILogger | (ASP.NET Core built-in) |

---

**End of Project Brief**

*This brief is ready for collaborative review and refinement. Please provide feedback, flag assumptions to validate, ask clarifying questions, or request changes to any section.*