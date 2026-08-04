using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.RescheduleRequests;

// Purpose:
// Defines the API request contract used when requesting a different appointment time for an existing booking.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class CreateBookingRescheduleRequest
{
    // Appointment date and time requested by the customer.
    // Validation: The value is required.
    [Required]
    public DateTimeOffset RequestedAppointmentAt { get; set; }

    // Customer-provided explanation for requesting the change.
    // Validation: Length cannot exceed 500 characters.
    // This value may be omitted when the related information is unavailable or not applicable.
    [StringLength(500)]
    public string? CustomerReason { get; set; }
}
