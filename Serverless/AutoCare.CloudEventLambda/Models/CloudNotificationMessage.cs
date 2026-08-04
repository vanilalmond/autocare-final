namespace AutoCare.CloudEventLambda.Models;

// Kept schema-compatible with AutoCare.Infrastructure.CloudNotificationEvent.
// Enum values are strings so the Lambda remains decoupled from the MVC project.
//
// Purpose:
// Defines the immutable notification event published by Lambda to Amazon SNS
// and later delivered through SQS to the AutoCare background worker.
//
// Contract fields:
// - EventId: Unique idempotency and trace identifier for this event.
// - OccurredAt: UTC timestamp showing when Lambda created the event.
// - RecipientUserId: Identity user who should receive the notification.
// - NotificationType: String category understood by the AutoCare consumer.
// - Title: Short user-facing notification heading.
// - Message: User-facing notification content.
// - RelatedEntityType: Optional category of the linked AutoCare record.
// - RelatedEntityId: Optional identifier of the linked AutoCare record.
//
// Developer guidance:
// Keep this positional-record order and serialized property names compatible
// with the consuming AutoCare event contract. The type intentionally uses
// strings instead of referencing MVC enums so the Lambda remains independently
// deployable and does not require the main application assembly.
public sealed record CloudNotificationMessage(
    Guid EventId,
    DateTimeOffset OccurredAt,
    string RecipientUserId,
    string NotificationType,
    string Title,
    string Message,
    string? RelatedEntityType,
    Guid? RelatedEntityId
);
