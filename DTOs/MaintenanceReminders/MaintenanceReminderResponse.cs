using AutoCare.Models.Enums;

namespace AutoCare.DTOs.MaintenanceReminders;

// Purpose:
// Defines the public response contract for maintenance reminder.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class MaintenanceReminderResponse
{
    // Unique identifier of the maintenance reminder.
    public Guid MaintenanceReminderId { get; set; }

    // Unique identifier of the vehicle associated with the record.
    public Guid VehicleId { get; set; }

    // Registration number of the vehicle associated with the booking.
    public string VehicleRegistrationNumber { get; set; } = string.Empty;

    // Latest known vehicle odometer reading in kilometres.
    // This value may be omitted when the related information is unavailable or not applicable.
    public int? CurrentMileageKm { get; set; }

    // Identifier of the booking related to this notification or payment.
    // This value may be omitted when the related information is unavailable or not applicable.
    public Guid? RelatedBookingId { get; set; }

    // Human-readable reference of the booking related to the record.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? RelatedBookingReference { get; set; }

    // Short user-facing title of the reminder, recommendation, or notification.
    public string Title { get; set; } = string.Empty;

    // Human-readable explanation of the service, item, transaction, or recommendation.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? Description { get; set; }

    // Calendar date on or before which the maintenance action should be performed.
    // This value may be omitted when the related information is unavailable or not applicable.
    public DateTimeOffset? DueDate { get; set; }

    // Vehicle mileage threshold at which the maintenance action becomes due.
    // This value may be omitted when the related information is unavailable or not applicable.
    public int? DueMileage { get; set; }

    // Current lifecycle status of the represented record.
    public MaintenanceReminderStatus Status { get; set; }

    // Indicates whether at least one configured date or mileage condition has been reached.
    public bool IsDue { get; set; }

    // Indicates whether the reminder is due based on its calendar date.
    public bool IsDueByDate { get; set; }

    // Indicates whether the reminder is due based on the vehicle mileage.
    public bool IsDueByMileage { get; set; }

    // UTC timestamp of the most recent upcoming-maintenance notification.
    // This value may be omitted when the related information is unavailable or not applicable.
    public DateTimeOffset? UpcomingNotificationSentAt { get; set; }

    // UTC timestamp of the most recent overdue reminder notification.
    // This value may be omitted when the related information is unavailable or not applicable.
    public DateTimeOffset? OverdueNotificationSentAt { get; set; }

    // UTC timestamp indicating when the work, reminder, or booking was completed.
    public DateTimeOffset? CompletedAt { get; set; }

    // Optional notes explaining how the reminder or task was completed.
    public string? CompletionNotes { get; set; }

    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; set; }

    // UTC timestamp indicating when the represented record was last modified.
    public DateTimeOffset UpdatedAt { get; set; }
}
