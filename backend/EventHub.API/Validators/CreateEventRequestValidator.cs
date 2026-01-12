using EventHub.API.Models;
using EventHub.Core.Enums;
using FluentValidation;

namespace EventHub.API.Validators;

/// <summary>
/// FluentValidation validator for CreateEventRequest.
/// Provides detailed validation rules with custom error messages.
/// </summary>
public class CreateEventRequestValidator : AbstractValidator<CreateEventRequest>
{
    private static readonly string[] ValidEventTypes = 
        Enum.GetNames<EventType>();

    public CreateEventRequestValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required")
            .MaximumLength(256)
            .WithMessage("User ID must not exceed 256 characters")
            .Matches(@"^[\w\-\.@]+$")
            .WithMessage("User ID contains invalid characters. Only letters, numbers, dots, hyphens, and @ are allowed");

        RuleFor(x => x.Type)
            .NotEmpty()
            .WithMessage("Event type is required")
            .Must(BeAValidEventType)
            .WithMessage(x => $"Invalid event type: '{x.Type}'. Valid types are: {string.Join(", ", ValidEventTypes)}");

        RuleFor(x => x.Description)
            .NotEmpty()
            .WithMessage("Description is required")
            .MaximumLength(1024)
            .WithMessage("Description must not exceed 1024 characters")
            .MinimumLength(3)
            .WithMessage("Description must be at least 3 characters long");
    }

    private static bool BeAValidEventType(string? type)
    {
        if (string.IsNullOrEmpty(type))
            return false;

        return Enum.TryParse<EventType>(type, ignoreCase: true, out _);
    }
}
