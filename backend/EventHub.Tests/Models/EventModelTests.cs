using EventHub.Core.Enums;
using EventHub.Core.Models;
using FluentAssertions;

namespace EventHub.Tests.Models;

public class EventModelTests
{
    [Fact]
    public void Event_WhenCreated_HasDefaultValues()
    {
        // Act
        var @event = new Event();

        // Assert
        @event.Id.Should().Be(Guid.Empty);
        @event.CreatedAt.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromSeconds(1));
        @event.ProcessedAt.Should().BeNull();
    }

    [Fact]
    public void Event_CanSetAllProperties()
    {
        // Arrange
        var id = Guid.NewGuid();
        var createdAt = DateTime.UtcNow;
        var processedAt = DateTime.UtcNow.AddSeconds(5);

        // Act
        var @event = new Event
        {
            Id = id,
            UserId = "user123",
            Type = EventType.Purchase,
            Description = "Purchased item",
            CreatedAt = createdAt,
            ProcessedAt = processedAt
        };

        // Assert
        @event.Id.Should().Be(id);
        @event.UserId.Should().Be("user123");
        @event.Type.Should().Be(EventType.Purchase);
        @event.Description.Should().Be("Purchased item");
        @event.CreatedAt.Should().Be(createdAt);
        @event.ProcessedAt.Should().Be(processedAt);
    }

    [Theory]
    [InlineData(EventType.PageView, 0)]
    [InlineData(EventType.Click, 1)]
    [InlineData(EventType.Purchase, 2)]
    public void EventType_HasCorrectIntValues(EventType type, int expectedValue)
    {
        // Assert
        ((int)type).Should().Be(expectedValue);
    }

    [Fact]
    public void EventType_CanParseFromString()
    {
        // Act & Assert
        Enum.TryParse<EventType>("Click", true, out var result).Should().BeTrue();
        result.Should().Be(EventType.Click);
    }
}
