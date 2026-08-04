using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.AdminBookings;

// Purpose:
// Defines the API request contract used when confirming a pending booking and setting its scheduled appointment time.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class ConfirmBookingRequest
{
    // Appointment timestamp confirmed by an administrator or manager.
    // Validation: The value is required.
    // This value may be omitted when the related information is unavailable or not applicable.
    [Required]
    public DateTimeOffset? ScheduledAppointmentAt { get; set; }

    // Optional internal notes entered by an administrator for operational context.
    // Validation: Length cannot exceed 1000 characters.
    [StringLength(1000)]
    public string? AdminNotes { get; set; }
}
