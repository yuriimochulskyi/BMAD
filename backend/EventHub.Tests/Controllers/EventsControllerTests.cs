using EventHub.API.Controllers;
using EventHub.API.Models;
using EventHub.API.Services;
using EventHub.Core.Enums;
using EventHub.Core.Interfaces;
using EventHub.Core.Models;
using FluentAssertions;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Moq;

namespace EventHub.Tests.Controllers;

public class EventsControllerTests
{
    private readonly Mock<IServiceBusPublisher> _mockPublisher;
    private readonly Mock<IEventRepository> _mockRepository;
    private readonly Mock<ILogger<EventsController>> _mockLogger;
    private readonly EventsController _controller;

    public EventsControllerTests()
    {
        _mockPublisher = new Mock<IServiceBusPublisher>();
        _mockRepository = new Mock<IEventRepository>();
        _mockLogger = new Mock<ILogger<EventsController>>();
        
        _controller = new EventsController(
            _mockPublisher.Object,
            _mockRepository.Object,
            _mockLogger.Object);

        // Setup HttpContext for TraceIdentifier
        _controller.ControllerContext = new ControllerContext
        {
            HttpContext = new DefaultHttpContext()
        };
    }

    [Fact]
    public async Task CreateEvent_WithValidRequest_Returns202Accepted()
    {
        // Arrange
        var request = new CreateEventRequest
        {
            UserId = "user123",
            Type = "Click",
            Description = "Test event"
        };

        _mockPublisher
            .Setup(p => p.PublishAsync(It.IsAny<string>(), It.IsAny<string>()))
            .Returns(Task.CompletedTask);

        // Act
        var result = await _controller.CreateEvent(request);

        // Assert
        var acceptedResult = result.Should().BeOfType<AcceptedResult>().Subject;
        var response = acceptedResult.Value.Should().BeOfType<CreateEventResponse>().Subject;
        response.CorrelationId.Should().NotBeNullOrEmpty();
    }

    // Note: Invalid event type validation is now handled by FluentValidation
    // and is tested in CreateEventRequestValidatorTests.cs

    [Fact]
    public async Task CreateEvent_WhenPublisherFails_Returns503ServiceUnavailable()
    {
        // Arrange
        var request = new CreateEventRequest
        {
            UserId = "user123",
            Type = "Click",
            Description = "Test event"
        };

        _mockPublisher
            .Setup(p => p.PublishAsync(It.IsAny<string>(), It.IsAny<string>()))
            .ThrowsAsync(new Exception("Service Bus unavailable"));

        // Act
        var result = await _controller.CreateEvent(request);

        // Assert
        var statusResult = result.Should().BeOfType<ObjectResult>().Subject;
        statusResult.StatusCode.Should().Be(503);
    }

    [Fact]
    public async Task GetEvents_WithNoFilters_ReturnsAllEvents()
    {
        // Arrange
        var events = new List<Event>
        {
            new() { Id = Guid.NewGuid(), UserId = "user1", Type = EventType.Click, Description = "Test 1", CreatedAt = DateTime.UtcNow },
            new() { Id = Guid.NewGuid(), UserId = "user2", Type = EventType.PageView, Description = "Test 2", CreatedAt = DateTime.UtcNow }
        };

        _mockRepository
            .Setup(r => r.GetFilteredAsync(null, null, null, null, 1, 10, "createdAt", false))
            .ReturnsAsync((events, 2));

        // Act
        var result = await _controller.GetEvents();

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<EventsListResponse>().Subject;
        response.Data.Should().HaveCount(2);
        response.Total.Should().Be(2);
    }

    [Fact]
    public async Task GetEvents_WithTypeFilter_FiltersCorrectly()
    {
        // Arrange
        var events = new List<Event>
        {
            new() { Id = Guid.NewGuid(), UserId = "user1", Type = EventType.Click, Description = "Click event", CreatedAt = DateTime.UtcNow }
        };

        _mockRepository
            .Setup(r => r.GetFilteredAsync(null, EventType.Click, null, null, 1, 10, "createdAt", false))
            .ReturnsAsync((events, 1));

        // Act
        var result = await _controller.GetEvents(type: "Click");

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<EventsListResponse>().Subject;
        response.Data.Should().HaveCount(1);
        response.Data.First().Type.Should().Be("Click");
    }

    [Fact]
    public async Task GetEvents_WithPagination_ReturnsCorrectPage()
    {
        // Arrange
        var events = new List<Event>
        {
            new() { Id = Guid.NewGuid(), UserId = "user1", Type = EventType.Click, Description = "Test", CreatedAt = DateTime.UtcNow }
        };

        _mockRepository
            .Setup(r => r.GetFilteredAsync(null, null, null, null, 2, 10, "createdAt", false))
            .ReturnsAsync((events, 15));

        // Act
        var result = await _controller.GetEvents(page: 2, pageSize: 10);

        // Assert
        var okResult = result.Should().BeOfType<OkObjectResult>().Subject;
        var response = okResult.Value.Should().BeOfType<EventsListResponse>().Subject;
        response.Page.Should().Be(2);
        response.PageSize.Should().Be(10);
        response.Total.Should().Be(15);
        response.TotalPages.Should().Be(2);
    }

    [Fact]
    public async Task GetEvents_WithPageSizeOverMax_CapsAt500()
    {
        // Arrange
        _mockRepository
            .Setup(r => r.GetFilteredAsync(null, null, null, null, 1, 500, "createdAt", false))
            .ReturnsAsync((new List<Event>(), 0));

        // Act
        var result = await _controller.GetEvents(pageSize: 1000);

        // Assert
        _mockRepository.Verify(r => r.GetFilteredAsync(null, null, null, null, 1, 500, "createdAt", false), Times.Once);
    }
}
