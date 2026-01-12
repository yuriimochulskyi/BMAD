using System.Text.Json;
using System.Threading.RateLimiting;
using EventHub.API.Models;
using EventHub.API.Services;
using EventHub.Core.Enums;
using EventHub.Core.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace EventHub.API.Controllers;

/// <summary>
/// API controller for event operations.
/// Handles event creation and retrieval with filtering.
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class EventsController : ControllerBase
{
    private readonly IServiceBusPublisher _serviceBusPublisher;
    private readonly IEventRepository _repository;
    private readonly ILogger<EventsController> _logger;

    public EventsController(
        IServiceBusPublisher serviceBusPublisher,
        IEventRepository repository,
        ILogger<EventsController> logger)
    {
        _serviceBusPublisher = serviceBusPublisher;
        _repository = repository;
        _logger = logger;
    }

    /// <summary>
    /// Submit a new event. Returns 202 Accepted immediately after queuing to Service Bus.
    /// </summary>
    [HttpPost]
    [EnableRateLimiting("sliding")]
    [ProducesResponseType(typeof(CreateEventResponse), StatusCodes.Status202Accepted)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> CreateEvent([FromBody] CreateEventRequest request)
    {
        var correlationId = HttpContext.TraceIdentifier;
        
        _logger.LogInformation(
            "[{CorrelationId}] Received event: UserId={UserId}, Type={Type}",
            correlationId, request.UserId, request.Type);

        // FluentValidation automatically validates and populates ModelState
        // No need for manual validation - it's handled by the validator

        try
        {
            // Serialize and publish to Service Bus
            var messageBody = JsonSerializer.Serialize(request);
            await _serviceBusPublisher.PublishAsync(messageBody, correlationId);

            _logger.LogInformation("[{CorrelationId}] Published to Service Bus", correlationId);

            return Accepted(new CreateEventResponse { CorrelationId = correlationId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "[{CorrelationId}] Failed to publish event to Service Bus", correlationId);
            return StatusCode(StatusCodes.Status503ServiceUnavailable, 
                new { error = "Service temporarily unavailable. Please try again later." });
        }
    }

    /// <summary>
    /// Get events with optional filtering and pagination.
    /// </summary>
    [HttpGet]
    [EnableRateLimiting("fixed")]
    [ProducesResponseType(typeof(EventsListResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<IActionResult> GetEvents(
        [FromQuery] string? userId = null,
        [FromQuery] string? type = null,
        [FromQuery] DateTime? dateFrom = null,
        [FromQuery] DateTime? dateTo = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 10,
        [FromQuery] string? sortBy = "createdAt",
        [FromQuery] string? sortDirection = "desc")
    {
        // Validate and constrain pagination parameters
        if (page < 1) page = 1;
        if (pageSize < 1) pageSize = 50;
        if (pageSize > 500) pageSize = 500;

        // Parse event type if provided
        EventType? eventType = null;
        if (!string.IsNullOrEmpty(type))
        {
            if (Enum.TryParse<EventType>(type, ignoreCase: true, out var parsedType))
            {
                eventType = parsedType;
            }
            else
            {
                _logger.LogWarning("Invalid event type filter: {Type}", type);
                // Don't fail, just ignore invalid filter
            }
        }

        _logger.LogInformation(
            "GetEvents: userId={UserId}, type={Type}, dateFrom={DateFrom}, dateTo={DateTo}, page={Page}, pageSize={PageSize}, sortBy={SortBy}, sortDirection={SortDirection}",
            userId, type, dateFrom, dateTo, page, pageSize, sortBy, sortDirection);

        var (events, totalCount) = await _repository.GetFilteredAsync(
            userId, eventType, dateFrom, dateTo, page, pageSize, sortBy, sortDirection == "asc");

        var response = new EventsListResponse
        {
            Data = events.Select(e => new EventResponse
            {
                Id = e.Id,
                UserId = e.UserId,
                Type = e.Type.ToString(),
                Description = e.Description,
                CreatedAt = e.CreatedAt
            }).ToList(),
            Total = totalCount,
            Page = page,
            PageSize = pageSize,
            TotalPages = (int)Math.Ceiling((double)totalCount / pageSize)
        };

        return Ok(response);
    }

    /// <summary>
    /// Get a single event by ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(EventResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetEventById(Guid id)
    {
        var @event = await _repository.GetByIdAsync(id);
        
        if (@event == null)
        {
            _logger.LogWarning("Event not found: {EventId}", id);
            return NotFound(new { error = $"Event with ID {id} not found" });
        }

        var response = new EventResponse
        {
            Id = @event.Id,
            UserId = @event.UserId,
            Type = @event.Type.ToString(),
            Description = @event.Description,
            CreatedAt = @event.CreatedAt
        };

        return Ok(response);
    }
}
