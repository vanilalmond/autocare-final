using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the service centre domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class ServiceCentre
{
    // Purpose:
    // Stores the unique identifier for the related service centre record.
    [Key]
    public Guid ServiceCentreId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the name displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(120)]
    public string Name { get; set; } = string.Empty;

    // Purpose:
    // Stores the address line1 value used by the service centre contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(150)]
    public string AddressLine1 { get; set; } = string.Empty;

    // Purpose:
    // Stores the address line2 value used by the service centre contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(150)]
    public string? AddressLine2 { get; set; }

    // Purpose:
    // Stores the city value used by the service centre contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(80)]
    public string City { get; set; } = string.Empty;

    // Purpose:
    // Stores the state value used by the service centre contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(80)]
    public string? State { get; set; }

    // Purpose:
    // Stores the postal code value used by the service centre contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(20)]
    public string? PostalCode { get; set; }

    // Purpose:
    // Stores the country value used by the service centre contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(80)]
    public string Country { get; set; } = "Malaysia";

    // Purpose:
    // Stores the contact number value used by the service centre contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(30)]
    public string ContactNumber { get; set; } = string.Empty;

    // Purpose:
    // Stores the email value used by the service centre contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length, must use a valid email-address format.
    [EmailAddress]
    [MaxLength(256)]
    public string? Email { get; set; }

    // Purpose:
    // Stores the opening time timestamp or date used to track this workflow.
    public TimeOnly OpeningTime { get; set; }

    // Purpose:
    // Stores the closing time timestamp or date used to track this workflow.
    public TimeOnly ClosingTime { get; set; }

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
    // Stores the service bookings value used by the service centre contract.
    public ICollection<ServiceBooking> ServiceBookings { get; set; }
        = new List<ServiceBooking>();

    public ICollection<ServiceCentreMechanicAssignment>
        MechanicAssignments { get; set; }
        = new List<ServiceCentreMechanicAssignment>();

    // Purpose:
    // Stores the inventory items value used by the service centre contract.
    public ICollection<ServiceCentreInventory> InventoryItems { get; set; }
        = new List<ServiceCentreInventory>();
}
