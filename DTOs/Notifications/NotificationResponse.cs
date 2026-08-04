using AutoCare.Models.Enums;

namespace AutoCare.DTOs.Notifications;

// Purpose:
// Defines the public response contract for notification.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class NotificationResponse
{
    // Unique identifier of the in-app notification.
    public Guid InAppNotificationId { get; set; }

    // Classification used by clients to select notification behaviour or presentation.
    public NotificationType NotificationType { get; set; }

    // Short user-facing title of the reminder, recommendation, or notification.
    public string Title { get; set; } = string.Empty;

    // Notification or progress message displayed to the recipient.
    public string Message { get; set; } = string.Empty;

    // Domain type of the record associated with the notification.
    // This value may be omitted when the related information is unavailable or not applicable.
    public NotificationRelatedEntityType? RelatedEntityType { get; set; }

    // Identifier of the domain record associated with the notification.
    // This value may be omitted when the related information is unavailable or not applicable.
    public Guid? RelatedEntityId { get; set; }

    // Indicates whether the notification has been opened by the recipient.
    public bool IsRead { get; set; }

    // UTC timestamp indicating when the recipient first read the notification.
    public DateTimeOffset? ReadAt { get; set; }

    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; set; }
}
