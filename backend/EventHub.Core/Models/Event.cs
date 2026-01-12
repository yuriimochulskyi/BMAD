using EventHub.Core.Enums;

namespace EventHub.Core.Models;

/// <summary>
/// Represents a user interaction event in the system.
/// This is the core domain entity.
/// </summary>
public class Event
{
    public Guid Id { get; set; }
    public string UserId { get; set; } = null!;
    public EventType Type { get; set; }
    public string Description { get; set; } = null!;
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ProcessedAt { get; set; }
}
