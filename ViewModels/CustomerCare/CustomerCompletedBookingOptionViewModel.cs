namespace AutoCare.ViewModels.CustomerCare;

// Purpose:
// Defines the view-model contract used by AutoCare's customer care user interface
// to present or collect information related to customer completed booking option.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CustomerCompletedBookingOptionViewModel
{
    // Purpose:
    // Stores the unique identifier for the related booking record.
    public Guid BookingId { get; init; }

    // Purpose:
    // Stores the unique identifier for the related vehicle record.
    public Guid VehicleId { get; init; }

    // Purpose:
    // Carries the booking reference value between the MVC controller and Razor view.
    public string BookingReference { get; init; } = string.Empty;

    // Purpose:
    // Carries the vehicle registration number value between the MVC controller and Razor view.
    public string VehicleRegistrationNumber { get; init; } = string.Empty;

    // Purpose:
    // Stores the completed at timestamp or date used to track this workflow.
    public DateTimeOffset CompletedAt { get; init; }
}
