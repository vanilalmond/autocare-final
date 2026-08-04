using AutoCare.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the in app notification domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class InAppNotification
{
    // Purpose:
    // Stores the unique identifier for the related in app notification record.
    [Key]
    public Guid InAppNotificationId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the unique identifier for the related recipient user record.
    // Validation: The submitted value must be supplied.
    [Required]
    public string RecipientUserId { get; set; } = string.Empty;

    // Purpose:
    // Stores the recipient user value used by the in app notification contract.
    public ApplicationUser RecipientUser { get; set; } = null!;

    // Purpose:
    // Stores the notification type value used by the in app notification contract.
    // Validation: The submitted value must be supplied.
    [Required]
    public NotificationType NotificationType { get; set; }

    // Purpose:
    // Stores the title displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    // Purpose:
    // Contains the user-facing message shown when additional guidance is required.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(1000)]
    public string Message { get; set; } = string.Empty;

    // Purpose:
    // Stores the related entity type value used by the in app notification contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public NotificationRelatedEntityType? RelatedEntityType { get; set; }

    // Purpose:
    // Stores the unique identifier for the related related entity record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public Guid? RelatedEntityId { get; set; }

    // Purpose:
    // Indicates whether is read is true for the current record or page state.
    public bool IsRead { get; set; }

    // Purpose:
    // Stores the read at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? ReadAt { get; set; }

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
