using System.Threading.RateLimiting;
using EventHub.API.Hubs;
using EventHub.API.Middleware;
using EventHub.API.Services;
using EventHub.API.Validators;
using EventHub.Core.Interfaces;
using EventHub.Data.DbContext;
using EventHub.Data.Repositories;
using FluentValidation;
using FluentValidation.AspNetCore;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

// Add Application Insights telemetry
builder.Services.AddApplicationInsightsTelemetry();

// Add controllers with FluentValidation
builder.Services.AddControllers();
builder.Services.AddFluentValidationAutoValidation();
builder.Services.AddValidatorsFromAssemblyContaining<CreateEventRequestValidator>();

// Add Swagger/OpenAPI
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new()
    {
        Title = "Event Hub API",
        Version = "v1",
        Description = "Real-time event collection and visualization API"
    });
});

// Add SignalR for real-time updates
builder.Services.AddSignalR();

// Configure CORS for Angular frontend
var allowedOrigins = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() 
    ?? new[] { "http://localhost:4200" };

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins(allowedOrigins)
            .AllowAnyMethod()
            .AllowAnyHeader()
            .AllowCredentials(); // Required for SignalR
    });
});

// Configure database context
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");
builder.Services.AddDbContext<EventHubDbContext>(options =>
{
    options.UseSqlServer(connectionString, sqlOptions =>
    {
        sqlOptions.EnableRetryOnFailure(
            maxRetryCount: 3,
            maxRetryDelay: TimeSpan.FromSeconds(5),
            errorNumbersToAdd: null);
    });
});

// Register repositories
builder.Services.AddScoped<IEventRepository, EventRepository>();

// Register Service Bus publisher
// Use MockServiceBusPublisher for local development without Azure Service Bus
var serviceBusConnectionString = builder.Configuration.GetConnectionString("ServiceBus");
if (string.IsNullOrEmpty(serviceBusConnectionString) || serviceBusConnectionString.Contains("[your-namespace]"))
{
    builder.Services.AddSingleton<IServiceBusPublisher, MockServiceBusPublisher>();
    builder.Logging.AddConsole();
}
else
{
    builder.Services.AddSingleton<IServiceBusPublisher, ServiceBusPublisher>();
}

// Add health checks
builder.Services.AddHealthChecks()
    .AddDbContextCheck<EventHubDbContext>();

// Add Rate Limiting
builder.Services.AddRateLimiter(options =>
{
    options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
    
    // Fixed window limiter for general API calls
    options.AddFixedWindowLimiter("fixed", opt =>
    {
        opt.PermitLimit = 100;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 10;
    });
    
    // Sliding window limiter for event creation (stricter)
    options.AddSlidingWindowLimiter("sliding", opt =>
    {
        opt.PermitLimit = 50;
        opt.Window = TimeSpan.FromMinutes(1);
        opt.SegmentsPerWindow = 6; // 10-second segments
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 5;
    });
    
    // Token bucket for burst traffic handling
    options.AddTokenBucketLimiter("token", opt =>
    {
        opt.TokenLimit = 20;
        opt.ReplenishmentPeriod = TimeSpan.FromSeconds(10);
        opt.TokensPerPeriod = 5;
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 5;
    });
    
    // Concurrency limiter for expensive operations
    options.AddConcurrencyLimiter("concurrency", opt =>
    {
        opt.PermitLimit = 10;
        opt.QueueProcessingOrder = QueueProcessingOrder.OldestFirst;
        opt.QueueLimit = 5;
    });
});

var app = builder.Build();

// Configure middleware pipeline
app.UseExceptionHandling();

// Enable Swagger in development
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/swagger/v1/swagger.json", "Event Hub API v1");
        options.RoutePrefix = "swagger";
    });
}

app.UseRouting();

app.UseCors();

app.UseRateLimiter();

app.UseAuthorization();

// Map endpoints
app.MapControllers();
app.MapHub<EventsHub>("/event-hub");
app.MapHealthChecks("/health");

// Apply migrations on startup (for development convenience)
// Assumption: Auto-migration is acceptable for this demo application
using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<EventHubDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    
    try
    {
        // Ensure database is created (uses EnsureCreated for simplicity in demo)
        // In production, use proper migrations
        dbContext.Database.EnsureCreated();
        logger.LogInformation("Database initialized successfully");
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Could not initialize database. Will retry on first request.");
    }
}

app.Logger.LogInformation("EventHub API started. Listening on configured URLs.");

app.Run();
