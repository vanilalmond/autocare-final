using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.MechanicBookings;

// Purpose:
// Defines the API request contract used when changing a mechanic booking to the next permitted work status.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class WorkStatusRequest
{
    // Optional contextual notes associated with the operation or record.
    // Validation: The value is required; length must be between 3 and 1000 characters.
    [Required]
    [StringLength(1000, MinimumLength = 3)]
    public string Notes { get; set; } = string.Empty;
}
