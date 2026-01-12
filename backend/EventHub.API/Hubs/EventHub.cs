using EventHub.API.Models;
using Microsoft.AspNetCore.SignalR;

namespace EventHub.API.Hubs;

/// <summary>
/// SignalR Hub for real-time event broadcasting to connected clients.
/// </summary>
public class EventsHub : Hub<IEventHubClient>
{
    private readonly ILogger<EventsHub> _logger;

    public EventsHub(ILogger<EventsHub> logger)
    {
        _logger = logger;
    }

    public override async Task OnConnectedAsync()
    {
        _logger.LogInformation("Client connected: {ConnectionId}", Context.ConnectionId);
        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception? exception)
    {
        _logger.LogInformation(
            "Client disconnected: {ConnectionId}. Exception: {Exception}",
            Context.ConnectionId,
            exception?.Message ?? "None");
        await base.OnDisconnectedAsync(exception);
    }
}

/// <summary>
/// Strongly-typed client interface for the EventHub.
/// Defines methods that can be called on connected clients.
/// </summary>
public interface IEventHubClient
{
    /// <summary>
    /// Receives a newly processed event.
    /// </summary>
    Task ReceiveEvent(EventResponse @event);
}
