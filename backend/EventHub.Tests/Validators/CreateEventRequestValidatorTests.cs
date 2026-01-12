using EventHub.API.Models;
using EventHub.API.Validators;
using FluentAssertions;
using Xunit;

namespace EventHub.Tests.Validators;

/// <summary>
/// Unit tests for CreateEventRequestValidator.
/// Tests all validation rules for event creation.
/// </summary>
public class CreateEventRequestValidatorTests
{
    private readonly CreateEventRequestValidator _validator;

    public CreateEventRequestValidatorTests()
    {
        _validator = new CreateEventRequestValidator();
    }

    #region Valid Requests

    [Fact]
    public async Task Validate_ValidRequest_ShouldPass()
    {
        // Arrange
        var request = new CreateEventRequest
        {
            UserId = "user-123",
            Type = "Click",
            Description = "User clicked the button"
        };

        // Act
        var result = await _validator.ValidateAsync(request);

        // Assert
        result.IsValid.Should().BeTrue();
        result.Errors.Should().BeEmpty();
    }

    [Theory]
    [InlineData("PageView")]
    [InlineData("Click")]
    [InlineData("Purchase")]
    [InlineData("pageview")]
    [InlineData("click")]
    [InlineData("PURCHASE")]
    public async Task Validate_ValidEventTypes_ShouldPass(string eventType)
    {
        // Arrange
        var request = new CreateEventRequest
        {
            UserId = "user-123",
            Type = eventType,
            Description = "Valid description"
        };

        // Act
        var result = await _validator.ValidateAsync(request);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    #endregion

    #region UserId Validation

    [Fact]
    public async Task Validate_EmptyUserId_ShouldFail()
    {
        // Arrange
        var request = new CreateEventRequest
        {
            UserId = "",
            Type = "Click",
            Description = "Valid description"
        };

        // Act
        var result = await _validator.ValidateAsync(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "UserId" && e.ErrorMessage == "User ID is required");
    }

    [Fact]
    public async Task Validate_UserIdTooLong_ShouldFail()
    {
        // Arrange
        var request = new CreateEventRequest
        {
            UserId = new string('a', 257),
            Type = "Click",
            Description = "Valid description"
        };

        // Act
        var result = await _validator.ValidateAsync(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "UserId" && e.ErrorMessage.Contains("256 characters"));
    }

    [Theory]
    [InlineData("user name")]  // space
    [InlineData("user<script>")]  // special chars
    [InlineData("user;drop")]  // semicolon
    public async Task Validate_UserIdWithInvalidCharacters_ShouldFail(string userId)
    {
        // Arrange
        var request = new CreateEventRequest
        {
            UserId = userId,
            Type = "Click",
            Description = "Valid description"
        };

        // Act
        var result = await _validator.ValidateAsync(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "UserId" && e.ErrorMessage.Contains("invalid characters"));
    }

    [Theory]
    [InlineData("user-123")]
    [InlineData("user.name")]
    [InlineData("user@domain.com")]
    [InlineData("User_Name")]
    public async Task Validate_UserIdWithValidCharacters_ShouldPass(string userId)
    {
        // Arrange
        var request = new CreateEventRequest
        {
            UserId = userId,
            Type = "Click",
            Description = "Valid description"
        };

        // Act
        var result = await _validator.ValidateAsync(request);

        // Assert
        result.IsValid.Should().BeTrue();
    }

    #endregion

    #region Type Validation

    [Fact]
    public async Task Validate_EmptyType_ShouldFail()
    {
        // Arrange
        var request = new CreateEventRequest
        {
            UserId = "user-123",
            Type = "",
            Description = "Valid description"
        };

        // Act
        var result = await _validator.ValidateAsync(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Type" && e.ErrorMessage == "Event type is required");
    }

    [Theory]
    [InlineData("InvalidType")]
    [InlineData("Clicked")]
    [InlineData("View")]
    [InlineData("Buy")]
    public async Task Validate_InvalidEventType_ShouldFail(string eventType)
    {
        // Arrange
        var request = new CreateEventRequest
        {
            UserId = "user-123",
            Type = eventType,
            Description = "Valid description"
        };

        // Act
        var result = await _validator.ValidateAsync(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Type" && e.ErrorMessage.Contains("Invalid event type"));
    }

    #endregion

    #region Description Validation

    [Fact]
    public async Task Validate_EmptyDescription_ShouldFail()
    {
        // Arrange
        var request = new CreateEventRequest
        {
            UserId = "user-123",
            Type = "Click",
            Description = ""
        };

        // Act
        var result = await _validator.ValidateAsync(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Description" && e.ErrorMessage == "Description is required");
    }

    [Fact]
    public async Task Validate_DescriptionTooShort_ShouldFail()
    {
        // Arrange
        var request = new CreateEventRequest
        {
            UserId = "user-123",
            Type = "Click",
            Description = "ab"
        };

        // Act
        var result = await _validator.ValidateAsync(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Description" && e.ErrorMessage.Contains("at least 3 characters"));
    }

    [Fact]
    public async Task Validate_DescriptionTooLong_ShouldFail()
    {
        // Arrange
        var request = new CreateEventRequest
        {
            UserId = "user-123",
            Type = "Click",
            Description = new string('a', 1025)
        };

        // Act
        var result = await _validator.ValidateAsync(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().Contain(e => e.PropertyName == "Description" && e.ErrorMessage.Contains("1024 characters"));
    }

    #endregion

    #region Multiple Errors

    [Fact]
    public async Task Validate_AllFieldsInvalid_ShouldReturnMultipleErrors()
    {
        // Arrange
        var request = new CreateEventRequest
        {
            UserId = "",
            Type = "Invalid",
            Description = ""
        };

        // Act
        var result = await _validator.ValidateAsync(request);

        // Assert
        result.IsValid.Should().BeFalse();
        result.Errors.Should().HaveCountGreaterThan(2);
    }

    #endregion
}
