using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the vehicle domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class Vehicle
{
    // Purpose:
    // Stores the unique identifier for the related vehicle record.
    [Key]
    public Guid VehicleId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the unique identifier for the related owner user record.
    // Validation: The submitted value must be supplied.
    [Required]
    public string OwnerUserId { get; set; } = string.Empty;

    // Purpose:
    // Stores the owner user value used by the vehicle contract.
    public ApplicationUser OwnerUser { get; set; } = null!;

    // Purpose:
    // Stores the registration number value used by the vehicle contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(20)]
    public string RegistrationNumber { get; set; } = string.Empty;

    // Purpose:
    // Stores the vin value used by the vehicle contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(17)]
    public string? Vin { get; set; }

    // Purpose:
    // Stores the manufacturer value used by the vehicle contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(80)]
    public string Manufacturer { get; set; } = string.Empty;

    // Purpose:
    // Stores the model value used by the vehicle contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(80)]
    public string Model { get; set; } = string.Empty;

    // Purpose:
    // Stores the variant value used by the vehicle contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(80)]
    public string? Variant { get; set; }

    // Purpose:
    // Stores the model year value used by the vehicle contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(1900, 2100)]
    public int? ModelYear { get; set; }

    // Purpose:
    // Stores the colour value used by the vehicle contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(40)]
    public string? Colour { get; set; }

    // Purpose:
    // Stores the mileage km value used by the vehicle contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(0, int.MaxValue)]
    public int? MileageKm { get; set; }

    // Purpose:
    // Stores the mileage updated at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? MileageUpdatedAt { get; set; }

    // Purpose:
    // Indicates whether is active is true for the current record or page state.
    public bool IsActive { get; set; } = true;

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the updated at timestamp or date used to track this workflow.
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the service bookings value used by the vehicle contract.
    public ICollection<ServiceBooking> ServiceBookings { get; set; }
        = new List<ServiceBooking>();

    // Purpose:
    // Stores the maintenance reminders value used by the vehicle contract.
    public ICollection<MaintenanceReminder> MaintenanceReminders { get; set; }
        = new List<MaintenanceReminder>();
}
