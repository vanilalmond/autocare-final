using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.AdminBookings;

// Purpose:
// Defines the view-model contract used by AutoCare's admin bookings user interface
// to present or collect information related to confirm admin booking.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class ConfirmAdminBookingViewModel
{
    // Purpose:
    // Stores the unique identifier for the related booking record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid BookingId { get; set; }

    // Purpose:
    // Carries the booking reference value between the MVC controller and Razor view.
    public string BookingReference { get; set; } = string.Empty;

    // Purpose:
    // Stores the customer full name displayed to users or submitted as part of the workflow.
    public string CustomerFullName { get; set; } = string.Empty;

    // Purpose:
    // Carries the vehicle registration number value between the MVC controller and Razor view.
    public string VehicleRegistrationNumber { get; set; } = string.Empty;

    // Purpose:
    // Stores the pending reschedule appointment at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? PendingRescheduleAppointmentAt { get; set; }

    // Purpose:
    // Stores the pending reschedule reason displayed to users or submitted as part of the workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? PendingRescheduleReason { get; set; }

    // Purpose:
    // Stores the scheduled appointment at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value must be supplied.
    [Required]
    [Display(Name = "Scheduled Appointment")]
    public DateTime? ScheduledAppointmentAt { get; set; }

    // Purpose:
    // Carries the admin notes value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [StringLength(500)]
    [Display(Name = "Administrator Notes")]
    public string? AdminNotes { get; set; }
}
