using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.Bookings;

// Purpose:
// Defines the API request contract used when cancelling an existing customer booking.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class CancelBookingRequest
{
    // Reason recorded when the booking or recommendation was cancelled.
    // Validation: The value is required; length must be between 5 and 500 characters.
    [Required]
    [StringLength(500, MinimumLength = 5)]
    public string CancellationReason { get; set; } = string.Empty;
}
