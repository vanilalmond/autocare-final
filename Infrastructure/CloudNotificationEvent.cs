using AutoCare.Models.Enums;

namespace AutoCare.Infrastructure;

// Type overview:
// Transport-safe cloud event containing the information required to materialize an in-app notification asynchronously.
public sealed record CloudNotificationEvent(
    Guid EventId,
    DateTimeOffset OccurredAt,
    string RecipientUserId,
    NotificationType NotificationType,
    string Title,
    string Message,
    NotificationRelatedEntityType? RelatedEntityType,
    Guid? RelatedEntityId
);
