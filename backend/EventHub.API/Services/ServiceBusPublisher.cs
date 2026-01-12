using Azure.Messaging.ServiceBus;

namespace EventHub.API.Services;

/// <summary>
/// Interface for publishing messages to Azure Service Bus.
/// </summary>
public interface IServiceBusPublisher
{
    /// <summary>
    /// Publishes a message to the Service Bus queue.
    /// </summary>
    Task PublishAsync(string messageBody, string correlationId);
}

/// <summary>
/// Azure Service Bus publisher implementation.
/// Publishes event messages to the queue for async processing.
/// </summary>
public class ServiceBusPublisher : IServiceBusPublisher, IAsyncDisposable
{
    private readonly ServiceBusClient _client;
    private readonly ServiceBusSender _sender;
    private readonly ILogger<ServiceBusPublisher> _logger;

    private const string QueueName = "event-hub-queue";

    public ServiceBusPublisher(IConfiguration config, ILogger<ServiceBusPublisher> logger)
    {
        _logger = logger;
        var connectionString = config.GetConnectionString("ServiceBus");
        
        if (string.IsNullOrEmpty(connectionString))
        {
            throw new InvalidOperationException("ServiceBus connection string is not configured");
        }

        _client = new ServiceBusClient(connectionString);
        _sender = _client.CreateSender(QueueName);
    }

    public async Task PublishAsync(string messageBody, string correlationId)
    {
        try
        {
            var message = new ServiceBusMessage(messageBody)
            {
                MessageId = correlationId,
                ContentType = "application/json"
            };

            await _sender.SendMessageAsync(message);
            _logger.LogInformation("[{CorrelationId}] Published message to Service Bus", correlationId);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[{CorrelationId}] Failed to publish message to Service Bus", correlationId);
            throw;
        }
    }

    public async ValueTask DisposeAsync()
    {
        await _sender.DisposeAsync();
        await _client.DisposeAsync();
    }
}
