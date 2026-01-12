namespace EventHub.Core.Enums;

/// <summary>
/// Represents the type of user event being tracked.
/// Values map to integers for database storage.
/// </summary>
public enum EventType
{
    PageView = 0,
    Click = 1,
    Purchase = 2
}
