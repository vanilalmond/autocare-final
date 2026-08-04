using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.Bookings;

// Purpose:
// Defines the view-model contract used by AutoCare's bookings user interface
// to present or collect information related to create customer reschedule.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CreateCustomerRescheduleRequestViewModel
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
    // Stores the current appointment at timestamp or date used to track this workflow.
    public DateTimeOffset CurrentAppointmentAt { get; set; }

    // Purpose:
    // Stores the pending reschedule appointment at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? PendingRescheduleAppointmentAt { get; set; }

    // Purpose:
    // Stores the requested appointment at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value must be supplied.
    [Required(ErrorMessage = "Select a future appointment date and time.")]
    [Display(Name = "New Preferred Appointment")]
    [DataType(DataType.DateTime)]
    public DateTime? RequestedAppointmentAt { get; set; }

    // Purpose:
    // Stores the customer reason displayed to users or submitted as part of the workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [StringLength(500)]
    [Display(Name = "Reason for Reschedule")]
    public string? CustomerReason { get; set; }
}
