using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.CustomerCare;

// Purpose:
// Defines the view-model contract used by AutoCare's customer care user interface
// to present or collect information related to customer feedback form.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CustomerFeedbackFormViewModel
{
    // Purpose:
    // Stores the unique identifier for the related service feedback record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public Guid? ServiceFeedbackId { get; set; }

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
    // Carries the rating value between the MVC controller and Razor view.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(1, 5)]
    public int Rating { get; set; }

    // Purpose:
    // Carries the comments value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [StringLength(1000)]
    public string? Comments { get; set; }

    // Purpose:
    // Indicates whether is edit is true for the current record or page state.
    // The value is computed from other properties so the controller and view can share
    // the same presentation rule without duplicating the condition.
    public bool IsEdit => ServiceFeedbackId.HasValue;
}
