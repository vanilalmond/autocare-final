using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the service feedback domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class ServiceFeedback
{
    // Purpose:
    // Stores the unique identifier for the related service feedback record.
    [Key]
    public Guid ServiceFeedbackId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the unique identifier for the related booking record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid BookingId { get; set; }

    // Purpose:
    // Stores the booking value used by the service feedback contract.
    public ServiceBooking Booking { get; set; } = null!;

    // Purpose:
    // Stores the unique identifier for the related customer user record.
    // Validation: The submitted value must be supplied.
    [Required]
    public string CustomerUserId { get; set; } = string.Empty;

    // Purpose:
    // Stores the customer user value used by the service feedback contract.
    public ApplicationUser CustomerUser { get; set; } = null!;

    // Purpose:
    // Stores the rating value used by the service feedback contract.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(1, 5)]
    public int Rating { get; set; }

    // Purpose:
    // Stores the comments value used by the service feedback contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(1000)]
    public string? Comments { get; set; }

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the updated at timestamp or date used to track this workflow.
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
