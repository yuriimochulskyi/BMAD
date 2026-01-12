using EventHub.Core.Enums;
using EventHub.Core.Models;
using EventHub.Data.DbContext;
using EventHub.Data.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Moq;

namespace EventHub.Tests.Repositories;

public class EventRepositoryTests : IDisposable
{
    private readonly EventHubDbContext _context;
    private readonly EventRepository _repository;
    private readonly Mock<ILogger<EventRepository>> _loggerMock;

    public EventRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<EventHubDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _context = new EventHubDbContext(options);
        _loggerMock = new Mock<ILogger<EventRepository>>();
        _repository = new EventRepository(_context, _loggerMock.Object);
    }

    public void Dispose()
    {
        _context.Dispose();
    }

    [Fact]
    public async Task CreateAsync_AddsEventToDatabase()
    {
        // Arrange
        var @event = new Event
        {
            Id = Guid.NewGuid(),
            UserId = "user123",
            Type = EventType.Click,
            Description = "Test event",
            CreatedAt = DateTime.UtcNow
        };

        // Act
        await _repository.CreateAsync(@event);

        // Assert
        var savedEvent = await _context.Events.FindAsync(@event.Id);
        savedEvent.Should().NotBeNull();
        savedEvent!.UserId.Should().Be("user123");
    }

    [Fact]
    public async Task GetByIdAsync_WithExistingId_ReturnsEvent()
    {
        // Arrange
        var @event = new Event
        {
            Id = Guid.NewGuid(),
            UserId = "user123",
            Type = EventType.PageView,
            Description = "Test event",
            CreatedAt = DateTime.UtcNow
        };
        await _context.Events.AddAsync(@event);
        await _context.SaveChangesAsync();

        // Act
        var result = await _repository.GetByIdAsync(@event.Id);

        // Assert
        result.Should().NotBeNull();
        result!.Id.Should().Be(@event.Id);
    }

    [Fact]
    public async Task GetByIdAsync_WithNonExistingId_ReturnsNull()
    {
        // Act
        var result = await _repository.GetByIdAsync(Guid.NewGuid());

        // Assert
        result.Should().BeNull();
    }

    [Fact]
    public async Task GetFilteredAsync_WithUserIdFilter_ReturnsMatchingEvents()
    {
        // Arrange
        await SeedTestEvents();

        // Act
        var (events, total) = await _repository.GetFilteredAsync("user1", null, null, null, 1, 50);

        // Assert
        events.Should().HaveCount(2);
        events.Should().AllSatisfy(e => e.UserId.Should().Be("user1"));
        total.Should().Be(2);
    }

    [Fact]
    public async Task GetFilteredAsync_WithTypeFilter_ReturnsMatchingEvents()
    {
        // Arrange
        await SeedTestEvents();

        // Act
        var (events, total) = await _repository.GetFilteredAsync(null, EventType.Click, null, null, 1, 50);

        // Assert
        events.Should().HaveCount(2);
        events.Should().AllSatisfy(e => e.Type.Should().Be(EventType.Click));
    }

    [Fact]
    public async Task GetFilteredAsync_WithDateRange_ReturnsMatchingEvents()
    {
        // Arrange
        await SeedTestEvents();
        var dateFrom = DateTime.UtcNow.AddDays(-1);
        var dateTo = DateTime.UtcNow.AddDays(1);

        // Act
        var (events, total) = await _repository.GetFilteredAsync(null, null, dateFrom, dateTo, 1, 50);

        // Assert
        events.Should().HaveCount(4);
    }

    [Fact]
    public async Task GetFilteredAsync_WithPagination_ReturnsCorrectPage()
    {
        // Arrange
        await SeedTestEvents();

        // Act
        var (events, total) = await _repository.GetFilteredAsync(null, null, null, null, 1, 2);

        // Assert
        events.Should().HaveCount(2);
        total.Should().Be(4);
    }

    [Fact]
    public async Task GetFilteredAsync_OrdersByCreatedAtDescending()
    {
        // Arrange
        await SeedTestEvents();

        // Act
        var (events, _) = await _repository.GetFilteredAsync(null, null, null, null, 1, 50);

        // Assert
        events.Should().BeInDescendingOrder(e => e.CreatedAt);
    }

    [Fact]
    public async Task MarkAsProcessedAsync_SetsProcessedAt()
    {
        // Arrange
        var @event = new Event
        {
            Id = Guid.NewGuid(),
            UserId = "user123",
            Type = EventType.Purchase,
            Description = "Test event",
            CreatedAt = DateTime.UtcNow
        };
        await _context.Events.AddAsync(@event);
        await _context.SaveChangesAsync();

        // Act
        await _repository.MarkAsProcessedAsync(@event.Id);

        // Assert
        var updatedEvent = await _context.Events.FindAsync(@event.Id);
        updatedEvent!.ProcessedAt.Should().NotBeNull();
        updatedEvent.ProcessedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(5));
    }

    private async Task SeedTestEvents()
    {
        var events = new List<Event>
        {
            new() { Id = Guid.NewGuid(), UserId = "user1", Type = EventType.Click, Description = "Event 1", CreatedAt = DateTime.UtcNow.AddMinutes(-4) },
            new() { Id = Guid.NewGuid(), UserId = "user1", Type = EventType.PageView, Description = "Event 2", CreatedAt = DateTime.UtcNow.AddMinutes(-3) },
            new() { Id = Guid.NewGuid(), UserId = "user2", Type = EventType.Click, Description = "Event 3", CreatedAt = DateTime.UtcNow.AddMinutes(-2) },
            new() { Id = Guid.NewGuid(), UserId = "user2", Type = EventType.Purchase, Description = "Event 4", CreatedAt = DateTime.UtcNow.AddMinutes(-1) }
        };

        await _context.Events.AddRangeAsync(events);
        await _context.SaveChangesAsync();
    }
}
