using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.RepairRecommendations;

// Purpose:
// Defines the API request contract used when recording the customer decision on an additional-repair recommendation.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class CustomerRepairDecisionRequest
{
    // Requested approval or rejection decision represented by the request.
    // Validation: The value is required; the value must match the configured format pattern.
    [Required]
    [RegularExpression(
        "^(APPROVE|REJECT)$",
        ErrorMessage = "Decision must be APPROVE or REJECT."
    )]
    public string Decision { get; set; } = string.Empty;

    // Optional contextual notes associated with the operation or record.
    // Validation: Length cannot exceed 500 characters.
    [StringLength(500)]
    public string? Notes { get; set; }
}
