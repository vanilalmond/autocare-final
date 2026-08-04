using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.MaintenanceReminders;

// Purpose:
// Defines the API request contract used when recording the latest known mileage for a customer vehicle.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class UpdateVehicleMileageRequest
{
    // Vehicle odometer reading measured in kilometres.
    // Validation: The value must fall within the configured numeric range.
    [Range(0, int.MaxValue)]
    public int MileageKm { get; set; }
}
