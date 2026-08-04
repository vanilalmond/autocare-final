using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.CustomerCare;

// Purpose:
// Defines the view-model contract used by AutoCare's customer care user interface
// to present or collect information related to update vehicle mileage.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class UpdateVehicleMileageViewModel
{
    // Purpose:
    // Stores the unique identifier for the related vehicle record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid VehicleId { get; set; }

    // Purpose:
    // Carries the registration number value between the MVC controller and Razor view.
    public string RegistrationNumber { get; set; } = string.Empty;

    // Purpose:
    // Carries the vehicle description value between the MVC controller and Razor view.
    public string VehicleDescription { get; set; } = string.Empty;

    // Purpose:
    // Carries the current mileage km value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public int? CurrentMileageKm { get; set; }

    // Purpose:
    // Carries the mileage km value between the MVC controller and Razor view.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(0, int.MaxValue)]
    [Display(Name = "Current Mileage (km)")]
    public int MileageKm { get; set; }
}
