using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.MaintenanceReminders;

// Purpose:
// Defines the API request contract used when creating a maintenance reminder for a customer vehicle.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class CreateMaintenanceReminderRequest
{
    // Short user-facing title of the reminder, recommendation, or notification.
    // Validation: The value is required; length must be between 2 and 150 characters.
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Title { get; set; } = string.Empty;

    // Human-readable explanation of the service, item, transaction, or recommendation.
    // Validation: Length cannot exceed 1000 characters.
    // This value may be omitted when the related information is unavailable or not applicable.
    [StringLength(1000)]
    public string? Description { get; set; }

    // Calendar date on or before which the maintenance action should be performed.
    // This value may be omitted when the related information is unavailable or not applicable.
    public DateTimeOffset? DueDate { get; set; }

    // Vehicle mileage threshold at which the maintenance action becomes due.
    // Validation: The value must fall within the configured numeric range.
    // This value may be omitted when the related information is unavailable or not applicable.
    [Range(0, int.MaxValue)]
    public int? DueMileage { get; set; }

    // Identifier of the booking related to this notification or payment.
    // This value may be omitted when the related information is unavailable or not applicable.
    public Guid? RelatedBookingId { get; set; }
}
