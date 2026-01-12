namespace EventHub.API.Models;

/// <summary>
/// Response model returned after successful event submission.
/// Contains the correlation ID for tracking the event through the pipeline.
/// </summary>
public class CreateEventResponse
{
    public string CorrelationId { get; set; } = null!;
}
