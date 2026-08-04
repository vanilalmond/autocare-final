using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.RepairRecommendations;

// Purpose:
// Defines the API request contract used when cancelling an unresolved additional-repair recommendation.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class CancelRepairRecommendationRequest
{
    // Optional contextual notes associated with the operation or record.
    // Validation: Length cannot exceed 500 characters.
    [StringLength(500)]
    public string? Notes { get; set; }
}
