using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.Vehicles;

// Purpose:
// Defines the shared input fields used when creating or updating vehicle.
//
// Derived request DTOs reuse these validation rules so the create and update
// endpoints accept a consistent vehicle-data shape. Service-layer logic must
// still normalize identifiers and enforce ownership and uniqueness rules.
public class VehicleInput
{
    // Vehicle registration or licence-plate number.
    // Validation: The value is required; length must be between 3 and 20 characters.
    [Required]
    [StringLength(20, MinimumLength = 3)]
    public string RegistrationNumber { get; set; } = string.Empty;

    // Optional 17-character vehicle identification number.
    // Validation: Length cannot exceed 17 characters; the value must be a valid 17-character VIN and cannot contain I, O, or Q.
    [StringLength(17)]
    [RegularExpression(
        @"^[A-HJ-NPR-Z0-9]{17}$",
        ErrorMessage =
            "VIN must contain 17 valid characters. I, O, and Q are not allowed."
    )]
    public string? Vin { get; set; }

    // Vehicle manufacturer or make.
    // Validation: The value is required; length cannot exceed 80 characters.
    [Required]
    [StringLength(80)]
    public string Manufacturer { get; set; } = string.Empty;

    // Vehicle model name.
    // Validation: The value is required; length cannot exceed 80 characters.
    [Required]
    [StringLength(80)]
    public string Model { get; set; } = string.Empty;

    // Optional vehicle trim, edition, or variant.
    // Validation: Length cannot exceed 80 characters.
    [StringLength(80)]
    public string? Variant { get; set; }

    // Optional manufacturing or model year recorded for the vehicle.
    // Validation: The value must remain between 1900 and 2100.
    [Range(1900, 2100)]
    public int? ModelYear { get; set; }

    // Optional exterior colour recorded for the vehicle.
    // Validation: Length cannot exceed 40 characters.
    [StringLength(40)]
    public string? Colour { get; set; }

    // Vehicle odometer reading measured in kilometres.
    // Validation: The value must fall within the configured numeric range.
    // This value may be omitted when the related information is unavailable or not applicable.
    [Range(0, int.MaxValue)]
    public int? MileageKm { get; set; }
}
