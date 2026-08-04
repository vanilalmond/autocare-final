using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.RepairRecommendations;

// Purpose:
// Defines the API request contract used when submitting an additional-repair recommendation for customer review.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class CreateRepairRecommendationRequest
{
    // Short user-facing title of the reminder, recommendation, or notification.
    // Validation: The value is required; length must be between 2 and 150 characters.
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    // Technical explanation or recommendation supplied by the mechanic.
    // Validation: Length cannot exceed 1000 characters.
    // This value may be omitted when the related information is unavailable or not applicable.
    [StringLength(1000)]
    public string? MechanicNotes { get; set; }

    // Collection of child items included in the parent response or request.
    // Validation: The value is required; at least 1 item must be supplied.
    [Required]
    [MinLength(1)]
    [MaxLength(20)]
    public List<CreateRepairRecommendationItemRequest> Items { get; set; }
        = new List<CreateRepairRecommendationItemRequest>();
}
