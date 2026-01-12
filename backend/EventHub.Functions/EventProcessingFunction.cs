using System.Text.Json;
using Azure.Messaging.ServiceBus;
using EventHub.Core.Enums;
using EventHub.Core.Interfaces;
using EventHub.Core.Models;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Extensions.Logging;

namespace EventHub.Functions;

/// <summary>
/// Azure Function that processes events from Service Bus queue.
/// Persists events to database and broadcasts to SignalR clients.
/// </summary>
public class EventProcessingFunction
{
    private readonly IEventRepository _repository;
    private readonly ILogger<EventProcessingFunction> _logger;

    public EventProcessingFunction(
        IEventRepository repository,
        ILogger<EventProcessingFunction> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    /// <summary>
    /// Triggered when a message arrives in the event-hub-queue.
    /// Processes the event and persists it to the database.
    /// </summary>
    [Function("ProcessEventFromQueue")]
    [SignalROutput(HubName = "EventHub", ConnectionStringSetting = "SignalRConnectionString")]
    public async Task<SignalRMessageAction?> Run(
        [ServiceBusTrigger("event-hub-queue", Connection = "ServiceBusConnection")]
        ServiceBusReceivedMessage message,
        FunctionContext context)
    {
        var correlationId = message.MessageId ?? Guid.NewGuid().ToString();

        _logger.LogInformation("[{CorrelationId}] Processing message from queue", correlationId);

        try
        {
            // Deserialize the message body
            var json = message.Body.ToString();
            var request = JsonSerializer.Deserialize<CreateEventRequest>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });

            if (request == null)
            {
                _logger.LogError("[{CorrelationId}] Failed to deserialize message body", correlationId);
                // Return null - message will be dead-lettered after max delivery count
                return null;
            }

            _logger.LogInformation(
                "[{CorrelationId}] Parsed event: UserId={UserId}, Type={Type}",
                correlationId, request.UserId, request.Type);

            // Parse event type
            if (!Enum.TryParse<EventType>(request.Type, ignoreCase: true, out var eventType))
            {
                _logger.LogError("[{CorrelationId}] Invalid event type: {Type}", correlationId, request.Type);
                return null;
            }

            // Create the event entity
            var @event = new Event
            {
                Id = Guid.NewGuid(),
                UserId = request.UserId,
                Type = eventType,
                Description = request.Description,
                CreatedAt = DateTime.UtcNow,
                ProcessedAt = null
            };

            // Persist to database
            await _repository.CreateAsync(@event);
            _logger.LogInformation("[{CorrelationId}] Persisted event: {EventId}", correlationId, @event.Id);

            // Mark as processed
            await _repository.MarkAsProcessedAsync(@event.Id);
            _logger.LogInformation("[{CorrelationId}] Marked event as processed", correlationId);

            // Broadcast to SignalR clients
            var eventDto = new EventDto
            {
                Id = @event.Id,
                UserId = @event.UserId,
                Type = @event.Type.ToString(),
                Description = @event.Description,
                CreatedAt = @event.CreatedAt
            };

            _logger.LogInformation("[{CorrelationId}] Broadcasting to SignalR clients", correlationId);

            return new SignalRMessageAction("ReceiveEvent")
            {
                Arguments = new object[] { eventDto }
            };
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[{CorrelationId}] Error processing message", correlationId);
            // Throwing will cause Service Bus to retry and eventually dead-letter
            throw;
        }
    }
}

/// <summary>
/// Request model matching the API's CreateEventRequest.
/// </summary>
public class CreateEventRequest
{
    public string UserId { get; set; } = null!;
    public string Type { get; set; } = null!;
    public string Description { get; set; } = null!;
}

/// <summary>
/// DTO for SignalR broadcast.
/// </summary>
public class EventDto
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = null!;
    public string Type { get; set; } = null!;
    public string Description { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}

/// <summary>
/// SignalR output binding action.
/// </summary>
public class SignalRMessageAction
{
    public SignalRMessageAction(string target)
    {
        Target = target;
    }

    public string Target { get; set; }
    public object[]? Arguments { get; set; }
}
