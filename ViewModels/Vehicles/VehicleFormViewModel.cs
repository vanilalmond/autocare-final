using AutoCare.DTOs.Vehicles;
using AutoCare.Models;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.Vehicles;

// Purpose:
// Defines the view-model contract used by AutoCare's vehicles user interface
// to present or collect information related to vehicle form.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class VehicleFormViewModel
{
    // Purpose:
    // Stores the unique identifier for the related vehicle record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public Guid? VehicleId { get; set; }

    // Purpose:
    // Carries the registration number value between the MVC controller and Razor view.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(20, MinimumLength = 3)]
    [Display(Name = "Registration Number")]
    public string RegistrationNumber { get; set; } = string.Empty;

    [StringLength(17)]
    [RegularExpression(
        @"^[A-HJ-NPR-Za-hj-npr-z0-9]{17}$",
        ErrorMessage =
            "VIN must contain 17 valid characters. I, O, and Q are not allowed."
    )]
    // Purpose:
    // Carries the vin value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    [Display(Name = "VIN")]
    public string? Vin { get; set; }

    // Purpose:
    // Carries the manufacturer value between the MVC controller and Razor view.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(80)]
    public string Manufacturer { get; set; } = string.Empty;

    // Purpose:
    // Carries the model value between the MVC controller and Razor view.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(80)]
    public string Model { get; set; } = string.Empty;

    // Purpose:
    // Carries the variant value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [StringLength(80)]
    public string? Variant { get; set; }

    // Purpose:
    // Carries the model year value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(1900, 2100)]
    [Display(Name = "Model Year")]
    public int? ModelYear { get; set; }

    // Purpose:
    // Carries the colour value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [StringLength(40)]
    public string? Colour { get; set; }

    // Purpose:
    // Carries the mileage km value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(0, int.MaxValue)]
    [Display(Name = "Mileage (km)")]
    public int? MileageKm { get; set; }

    // Purpose:
    // Maps internal data into the to vehicle input representation expected by the caller.
    //
    // Called by:
    // A controller, service, or helper calls this method before returning or forwarding data.
    //
    // Process:
    // It copies only the required fields and keeps persistence or infrastructure details outside the public contract.
    //
    // Returns:
    // It returns the newly constructed mapped value.
    public VehicleInput ToVehicleInput()
    {
        return new VehicleInput
        {
            RegistrationNumber = RegistrationNumber,
            Vin = Vin,
            Manufacturer = Manufacturer,
            Model = Model,
            Variant = Variant,
            ModelYear = ModelYear,
            Colour = Colour,
            MileageKm = MileageKm
        };
    }

    // Purpose:
    // Performs the from vehicle operation required by VehicleFormViewModel.
    //
    // Called by:
    // The surrounding AutoCare workflow calls this method when this operation is required.
    //
    // Inputs:
    // - vehicle: Supplies the vehicle value required by this operation.
    //
    // Process:
    // It processes the supplied values according to the local validation and business rules.
    //
    // Returns:
    // It returns the method's declared result and surfaces expected failures through its existing contract.
    public static VehicleFormViewModel FromVehicle(Vehicle vehicle)
    {
        return new VehicleFormViewModel
        {
            VehicleId = vehicle.VehicleId,
            RegistrationNumber = vehicle.RegistrationNumber,
            Vin = vehicle.Vin,
            Manufacturer = vehicle.Manufacturer,
            Model = vehicle.Model,
            Variant = vehicle.Variant,
            ModelYear = vehicle.ModelYear,
            Colour = vehicle.Colour,
            MileageKm = vehicle.MileageKm
        };
    }
}
