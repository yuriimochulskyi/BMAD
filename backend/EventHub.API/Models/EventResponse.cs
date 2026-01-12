namespace EventHub.API.Models;

/// <summary>
/// Response model for a single event.
/// </summary>
public class EventResponse
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = null!;
    public string Type { get; set; } = null!;
    public string Description { get; set; } = null!;
    public DateTime CreatedAt { get; set; }
}
