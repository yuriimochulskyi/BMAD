using System.ComponentModel.DataAnnotations;

namespace EventHub.API.Models;

/// <summary>
/// Request model for creating a new event via the API.
/// </summary>
public class CreateEventRequest
{
    [Required(ErrorMessage = "UserId is required")]
    [StringLength(256, ErrorMessage = "UserId cannot exceed 256 characters")]
    public string UserId { get; set; } = null!;

    [Required(ErrorMessage = "Type is required")]
    public string Type { get; set; } = null!;

    [Required(ErrorMessage = "Description is required")]
    [StringLength(1024, ErrorMessage = "Description cannot exceed 1024 characters")]
    public string Description { get; set; } = null!;
}
