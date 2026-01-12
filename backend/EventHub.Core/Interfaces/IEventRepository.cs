using EventHub.Core.Enums;
using EventHub.Core.Models;

namespace EventHub.Core.Interfaces;

/// <summary>
/// Repository interface for Event persistence operations.
/// Abstracts the data access layer from the business logic.
/// </summary>
public interface IEventRepository
{
    /// <summary>
    /// Creates a new event in the database.
    /// </summary>
    Task CreateAsync(Event @event);

    /// <summary>
    /// Retrieves an event by its unique identifier.
    /// </summary>
    Task<Event?> GetByIdAsync(Guid id);

    /// <summary>
    /// Retrieves events with optional filtering, sorting and pagination.
    /// </summary>
    Task<(List<Event> Events, int TotalCount)> GetFilteredAsync(
        string? userId,
        EventType? type,
        DateTime? dateFrom,
        DateTime? dateTo,
        int page,
        int pageSize,
        string? sortBy = "createdAt",
        bool sortAscending = false);

    /// <summary>
    /// Marks an event as processed by setting the ProcessedAt timestamp.
    /// </summary>
    Task MarkAsProcessedAsync(Guid id);
}
