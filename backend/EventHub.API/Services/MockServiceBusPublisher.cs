using System.Text.Json;
using EventHub.API.Hubs;
using EventHub.API.Models;
using EventHub.Core.Enums;
using EventHub.Core.Interfaces;
using EventHub.Core.Models;
using Microsoft.AspNetCore.SignalR;

namespace EventHub.API.Services;

/// <summary>
/// Mock implementation of IServiceBusPublisher for local development.
/// Instead of sending to Service Bus, it directly saves to DB and broadcasts via SignalR.
/// This simulates the full pipeline for demo purposes without needing Azure resources.
/// </summary>
public class MockServiceBusPublisher : IServiceBusPublisher
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IHubContext<EventsHub, IEventHubClient> _hubContext;
    private readonly ILogger<MockServiceBusPublisher> _logger;

    public MockServiceBusPublisher(
        IServiceProvider serviceProvider,
        IHubContext<EventsHub, IEventHubClient> hubContext,
        ILogger<MockServiceBusPublisher> logger)
    {
        _serviceProvider = serviceProvider;
        _hubContext = hubContext;
        _logger = logger;
    }

    public async Task PublishAsync(string messageBody, string correlationId)
    {
        _logger.LogInformation(
            "[{CorrelationId}] [MOCK] Processing event directly (bypassing Service Bus)",
            correlationId);

        try
        {
            // Deserialize the request
            var request = JsonSerializer.Deserialize<CreateEventRequest>(messageBody, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (request == null)
            {
                _logger.LogError("[{CorrelationId}] Failed to deserialize message", correlationId);
                return;
            }

            // Parse event type
            if (!Enum.TryParse<EventType>(request.Type, ignoreCase: true, out var eventType))
            {
                _logger.LogError("[{CorrelationId}] Invalid event type: {Type}", correlationId, request.Type);
                return;
            }

            // Create event entity
            var @event = new Event
            {
                Id = Guid.NewGuid(),
                UserId = request.UserId,
                Type = eventType,
                Description = request.Description,
                CreatedAt = DateTime.UtcNow,
                ProcessedAt = DateTime.UtcNow
            };

            // Save to database using a scoped repository
            using (var scope = _serviceProvider.CreateScope())
            {
                var repository = scope.ServiceProvider.GetRequiredService<IEventRepository>();
                await repository.CreateAsync(@event);
                _logger.LogInformation("[{CorrelationId}] Event saved to database: {EventId}", correlationId, @event.Id);
            }

            // Broadcast to SignalR clients
            var eventResponse = new EventResponse
            {
                Id = @event.Id,
                UserId = @event.UserId,
                Type = @event.Type.ToString(),
                Description = @event.Description,
                CreatedAt = @event.CreatedAt
            };

            await _hubContext.Clients.All.ReceiveEvent(eventResponse);
            _logger.LogInformation("[{CorrelationId}] Event broadcasted to SignalR clients", correlationId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[{CorrelationId}] Error processing event", correlationId);
            throw;
        }
    }
}
