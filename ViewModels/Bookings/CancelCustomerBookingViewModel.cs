using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.Bookings;

// Purpose:
// Defines the view-model contract used by AutoCare's bookings user interface
// to present or collect information related to cancel customer booking.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CancelCustomerBookingViewModel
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
    // Carries the vehicle registration number value between the MVC controller and Razor view.
    public string VehicleRegistrationNumber { get; set; } = string.Empty;

    // Purpose:
    // Stores the appointment at timestamp or date used to track this workflow.
    public DateTimeOffset AppointmentAt { get; set; }

    // Purpose:
    // Stores the cancellation reason displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(500, MinimumLength = 5)]
    [Display(Name = "Reason for Cancellation")]
    public string CancellationReason { get; set; } = string.Empty;
}
