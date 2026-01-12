using EventHub.Core.Enums;
using EventHub.Core.Interfaces;
using EventHub.Core.Models;
using EventHub.Data.DbContext;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace EventHub.Data.Repositories;

/// <summary>
/// Entity Framework Core implementation of IEventRepository.
/// Handles all database operations for Event entities.
/// </summary>
public class EventRepository : IEventRepository
{
    private readonly EventHubDbContext _context;
    private readonly ILogger<EventRepository> _logger;

    public EventRepository(EventHubDbContext context, ILogger<EventRepository> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task CreateAsync(Event @event)
    {
        _context.Events.Add(@event);
        await _context.SaveChangesAsync();
        _logger.LogInformation("Event created: {EventId} for user {UserId}", @event.Id, @event.UserId);
    }

    public async Task<Event?> GetByIdAsync(Guid id)
    {
        return await _context.Events.FindAsync(id);
    }

    public async Task<(List<Event> Events, int TotalCount)> GetFilteredAsync(
        string? userId,
        EventType? type,
        DateTime? dateFrom,
        DateTime? dateTo,
        int page,
        int pageSize,
        string? sortBy = "createdAt",
        bool sortAscending = false)
    {
        var query = _context.Events.AsQueryable();

        // Case-insensitive partial match (LIKE '%value%' in SQL)
        if (!string.IsNullOrEmpty(userId))
        {
            query = query.Where(e => e.UserId.Contains(userId));
        }

        if (type.HasValue)
        {
            query = query.Where(e => e.Type == type.Value);
        }

        if (dateFrom.HasValue)
        {
            query = query.Where(e => e.CreatedAt >= dateFrom.Value);
        }

        if (dateTo.HasValue)
        {
            query = query.Where(e => e.CreatedAt <= dateTo.Value);
        }

        var totalCount = await query.CountAsync();

        // Apply sorting
        query = sortBy?.ToLowerInvariant() switch
        {
            "userid" => sortAscending ? query.OrderBy(e => e.UserId) : query.OrderByDescending(e => e.UserId),
            "type" => sortAscending ? query.OrderBy(e => e.Type) : query.OrderByDescending(e => e.Type),
            "createdat" or _ => sortAscending ? query.OrderBy(e => e.CreatedAt) : query.OrderByDescending(e => e.CreatedAt)
        };

        var events = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        _logger.LogInformation(
            "Retrieved {EventCount} events (page {Page}, total {TotalCount})",
            events.Count, page, totalCount);

        return (events, totalCount);
    }

    public async Task MarkAsProcessedAsync(Guid id)
    {
        var @event = await _context.Events.FindAsync(id);
        if (@event != null)
        {
            @event.ProcessedAt = DateTime.UtcNow;
            await _context.SaveChangesAsync();
            _logger.LogInformation("Event marked as processed: {EventId}", id);
        }
        else
        {
            _logger.LogWarning("Attempted to mark non-existent event as processed: {EventId}", id);
        }
    }
}
