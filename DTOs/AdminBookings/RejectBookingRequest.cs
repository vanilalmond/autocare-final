using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.AdminBookings;

// Purpose:
// Defines the API request contract used when rejecting a booking with an administrator-provided reason.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class RejectBookingRequest
{
    // Required explanation recorded when an administrator rejects the request.
    // Validation: The value is required; length must be between 5 and 500 characters.
    [Required]
    [StringLength(500, MinimumLength = 5)]
    public string RejectionReason { get; set; } = string.Empty;

    // Optional internal notes entered by an administrator for operational context.
    // Validation: Length cannot exceed 1000 characters.
    [StringLength(1000)]
    public string? AdminNotes { get; set; }
}
