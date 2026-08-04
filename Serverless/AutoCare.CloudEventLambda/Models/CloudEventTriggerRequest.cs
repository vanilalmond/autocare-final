namespace AutoCare.CloudEventLambda.Models;

// Purpose:
// Defines the JSON request contract accepted by the API Gateway Lambda endpoint.
//
// Developer guidance:
// API Gateway request bodies are deserialized into this type before validation.
// Keep the property names compatible with the event producer. This is a transport
// contract only; it is not an Entity Framework model and is never written directly
// to the AutoCare PostgreSQL database.
public sealed class CloudEventTriggerRequest
{
    // Purpose:
    // Identifies the AutoCare user who should receive the resulting notification.
    // The handler requires a non-empty value no longer than the Identity key limit.
    public string RecipientUserId { get; init; } = string.Empty;

    // Purpose:
    // Supplies the notification category used for routing and display.
    // The handler validates this string against its supported notification values.
    public string NotificationType { get; init; } = string.Empty;

    // Purpose:
    // Supplies the short notification heading displayed to the recipient.
    // The handler requires this value and limits its trimmed length.
    public string Title { get; init; } = string.Empty;

    // Purpose:
    // Supplies the user-facing notification content delivered by the downstream worker.
    // The handler requires this value and limits its trimmed length.
    public string Message { get; init; } = string.Empty;

    // Purpose:
    // Optionally identifies the type of AutoCare record associated with the notification.
    // This value must be supplied together with RelatedEntityId.
    public string? RelatedEntityType { get; init; }

    // Purpose:
    // Optionally identifies the specific AutoCare record associated with the notification.
    // This value must be supplied together with RelatedEntityType.
    public Guid? RelatedEntityId { get; init; }
}
