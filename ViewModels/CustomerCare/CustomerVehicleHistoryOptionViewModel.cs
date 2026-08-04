namespace AutoCare.ViewModels.CustomerCare;

// Purpose:
// Defines the view-model contract used by AutoCare's customer care user interface
// to present or collect information related to customer vehicle history option.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CustomerVehicleHistoryOptionViewModel
{
    // Purpose:
    // Stores the unique identifier for the related vehicle record.
    public Guid VehicleId { get; init; }

    // Purpose:
    // Carries the registration number value between the MVC controller and Razor view.
    public string RegistrationNumber { get; init; } = string.Empty;

    // Purpose:
    // Stores the display name displayed to users or submitted as part of the workflow.
    public string DisplayName { get; init; } = string.Empty;

    // Purpose:
    // Carries the mileage km value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public int? MileageKm { get; init; }
}
