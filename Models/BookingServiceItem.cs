using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the booking service item domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class BookingServiceItem
{
    // Purpose:
    // Stores the unique identifier for the related booking service item record.
    [Key]
    public Guid BookingServiceItemId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the unique identifier for the related booking record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid BookingId { get; set; }

    // Purpose:
    // Stores the service booking value used by the booking service item contract.
    public ServiceBooking ServiceBooking { get; set; } = null!;

    // Purpose:
    // Stores the unique identifier for the related service type record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid ServiceTypeId { get; set; }

    // Purpose:
    // Stores the service type value used by the booking service item contract.
    public ServiceType ServiceType { get; set; } = null!;

    // Purpose:
    // Stores the service code snapshot value used by the booking service item contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(30)]
    public string ServiceCodeSnapshot { get; set; } = string.Empty;

    // Purpose:
    // Stores the service name snapshot value used by the booking service item contract.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(120)]
    public string ServiceNameSnapshot { get; set; } = string.Empty;

    // Purpose:
    // Stores the base price at booking value used by the booking service item contract.
    public decimal BasePriceAtBooking { get; set; }

    // Purpose:
    // Stores the estimated duration minutes at booking value used by the booking service item contract.
    public int EstimatedDurationMinutesAtBooking { get; set; }

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
