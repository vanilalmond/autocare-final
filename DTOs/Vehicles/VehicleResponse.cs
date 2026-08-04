namespace AutoCare.DTOs.Vehicles;

// Purpose:
// Defines the public response contract for vehicle.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class VehicleResponse
{
    // Unique identifier of the vehicle associated with the record.
    public Guid VehicleId { get; set; }
    // Vehicle registration or licence-plate number.
    public string RegistrationNumber { get; set; } = string.Empty;
    // Optional 17-character vehicle identification number.
    public string? Vin { get; set; }
    // Vehicle manufacturer or make.
    public string Manufacturer { get; set; } = string.Empty;
    // Vehicle model name.
    public string Model { get; set; } = string.Empty;
    // Optional vehicle trim, edition, or variant.
    public string? Variant { get; set; }
    // Optional manufacturing or model year recorded for the vehicle.
    public int? ModelYear { get; set; }
    // Optional exterior colour recorded for the vehicle.
    public string? Colour { get; set; }
    // Vehicle odometer reading measured in kilometres.
    // This value may be omitted when the related information is unavailable or not applicable.
    public int? MileageKm { get; set; }
    // Indicates whether the represented account or catalogue record is available for current
    // operations.
    public bool IsActive { get; set; }
    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; set; }
}
