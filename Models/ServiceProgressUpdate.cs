using AutoCare.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the service progress update domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class ServiceProgressUpdate
{
    // Purpose:
    // Stores the unique identifier for the related service progress update record.
    [Key]
    public Guid ServiceProgressUpdateId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the unique identifier for the related booking record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid BookingId { get; set; }

    // Purpose:
    // Stores the booking value used by the service progress update contract.
    public ServiceBooking Booking { get; set; } = null!;

    // Purpose:
    // Stores the unique identifier for the related mechanic user record.
    // Validation: The submitted value must be supplied.
    [Required]
    public string MechanicUserId { get; set; } = string.Empty;

    // Purpose:
    // Stores the mechanic user value used by the service progress update contract.
    public ApplicationUser MechanicUser { get; set; } = null!;

    // Purpose:
    // Stores the current status value that controls available workflow actions.
    public BookingStatus Status { get; set; }

    // Purpose:
    // Stores the notes displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(1000)]
    public string Notes { get; set; } = string.Empty;

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
