using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the booking assignment domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class BookingAssignment
{
    // Purpose:
    // Stores the unique identifier for the related booking assignment record.
    [Key]
    public Guid BookingAssignmentId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the unique identifier for the related booking record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid BookingId { get; set; }

    // Purpose:
    // Stores the booking value used by the booking assignment contract.
    public ServiceBooking Booking { get; set; } = null!;

    // Purpose:
    // Stores the unique identifier for the related mechanic user record.
    // Validation: The submitted value must be supplied.
    [Required]
    public string MechanicUserId { get; set; } = string.Empty;

    // Purpose:
    // Stores the mechanic user value used by the booking assignment contract.
    public ApplicationUser MechanicUser { get; set; } = null!;

    // Purpose:
    // Stores the unique identifier for the related assigned by user record.
    // Validation: The submitted value must be supplied.
    [Required]
    public string AssignedByUserId { get; set; } = string.Empty;

    // Purpose:
    // Stores the assigned by user value used by the booking assignment contract.
    public ApplicationUser AssignedByUser { get; set; } = null!;

    // Purpose:
    // Stores the assignment notes value used by the booking assignment contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(500)]
    public string? AssignmentNotes { get; set; }

    // Purpose:
    // Stores the assigned at timestamp or date used to track this workflow.
    public DateTimeOffset AssignedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the updated at timestamp or date used to track this workflow.
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
