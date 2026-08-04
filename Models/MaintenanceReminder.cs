using AutoCare.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the maintenance reminder domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class MaintenanceReminder
{
    // Purpose:
    // Stores the unique identifier for the related maintenance reminder record.
    [Key]
    public Guid MaintenanceReminderId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the unique identifier for the related vehicle record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid VehicleId { get; set; }

    // Purpose:
    // Stores the vehicle value used by the maintenance reminder contract.
    public Vehicle Vehicle { get; set; } = null!;

    // Purpose:
    // Stores the unique identifier for the related created by user record.
    // Validation: The submitted value must be supplied.
    [Required]
    public string CreatedByUserId { get; set; } = string.Empty;

    // Purpose:
    // Stores the created by user value used by the maintenance reminder contract.
    public ApplicationUser CreatedByUser { get; set; } = null!;

    // Purpose:
    // Stores the unique identifier for the related related booking record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public Guid? RelatedBookingId { get; set; }

    // Purpose:
    // Stores the related booking value used by the maintenance reminder contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public ServiceBooking? RelatedBooking { get; set; }

    // Purpose:
    // Stores the title displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    // Purpose:
    // Stores the description displayed to users or submitted as part of the workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(1000)]
    public string? Description { get; set; }

    // Purpose:
    // Stores the due date timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? DueDate { get; set; }

    // Purpose:
    // Stores the due mileage value used by the maintenance reminder contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public int? DueMileage { get; set; }

    // Purpose:
    // Stores the current status value that controls available workflow actions.
    public MaintenanceReminderStatus Status { get; set; }
        = MaintenanceReminderStatus.Active;

    // Purpose:
    // Stores the upcoming notification sent at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? UpcomingNotificationSentAt { get; set; }

    // Purpose:
    // Stores the overdue notification sent at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? OverdueNotificationSentAt { get; set; }

    // Purpose:
    // Stores the completed at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? CompletedAt { get; set; }

    // Purpose:
    // Stores the unique identifier for the related completed by user record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? CompletedByUserId { get; set; }

    // Purpose:
    // Stores the completed by user value used by the maintenance reminder contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public ApplicationUser? CompletedByUser { get; set; }

    // Purpose:
    // Stores the completion notes value used by the maintenance reminder contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(500)]
    public string? CompletionNotes { get; set; }

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the updated at timestamp or date used to track this workflow.
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
