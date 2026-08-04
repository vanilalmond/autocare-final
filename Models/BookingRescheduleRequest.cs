using AutoCare.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the booking reschedule domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class BookingRescheduleRequest
{
    // Purpose:
    // Stores the unique identifier for the related booking reschedule request record.
    [Key]
    public Guid BookingRescheduleRequestId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the unique identifier for the related booking record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid BookingId { get; set; }

    // Purpose:
    // Stores the booking value used by the booking reschedule contract.
    public ServiceBooking Booking { get; set; } = null!;

    // Purpose:
    // Stores the unique identifier for the related requested by customer user record.
    // Validation: The submitted value must be supplied.
    [Required]
    public string RequestedByCustomerUserId { get; set; } = string.Empty;

    // Purpose:
    // Stores the requested by customer user value used by the booking reschedule contract.
    public ApplicationUser RequestedByCustomerUser { get; set; } = null!;

    // Purpose:
    // Stores the requested appointment at timestamp or date used to track this workflow.
    public DateTimeOffset RequestedAppointmentAt { get; set; }

    // Purpose:
    // Stores the customer reason displayed to users or submitted as part of the workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(500)]
    public string? CustomerReason { get; set; }

    // Purpose:
    // Stores the current status value that controls available workflow actions.
    public BookingRescheduleRequestStatus Status { get; set; }
        = BookingRescheduleRequestStatus.Pending;

    // Purpose:
    // Stores the admin decision notes value used by the booking reschedule contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(500)]
    public string? AdminDecisionNotes { get; set; }

    // Purpose:
    // Stores the unique identifier for the related decided by admin user record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? DecidedByAdminUserId { get; set; }

    // Purpose:
    // Stores the decided by admin user value used by the booking reschedule contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public ApplicationUser? DecidedByAdminUser { get; set; }

    // Purpose:
    // Stores the decided at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? DecidedAt { get; set; }

    // Purpose:
    // Stores the cancelled at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? CancelledAt { get; set; }

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the updated at timestamp or date used to track this workflow.
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
