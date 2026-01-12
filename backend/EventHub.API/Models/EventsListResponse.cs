namespace EventHub.API.Models;

/// <summary>
/// Paginated response model for list of events.
/// </summary>
public class EventsListResponse
{
    public List<EventResponse> Data { get; set; } = new();
    public int Total { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
}
