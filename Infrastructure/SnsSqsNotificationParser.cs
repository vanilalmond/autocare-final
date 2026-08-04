using AutoCare.Models.Enums;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AutoCare.Infrastructure;

// Type overview:
// Validates and unwraps an SNS envelope delivered through SQS, then deserializes the embedded AutoCare notification event.
public static class SnsSqsNotificationParser
{
    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    // Purpose:
    // Parses an SQS body that may contain an SNS envelope and extracts a validated AutoCare notification event.
    //
    // Process:
    // Rejects blank/invalid JSON, validates the optional SNS topic ARN, reads the embedded Message payload when present, deserializes the event, and applies field-level validation.
    //
    // Returns:
    // Returns Success with the event or Invalid with a safe reason; it does not throw for malformed messages.
    public static SnsSqsNotificationParseResult Parse(
        string? rawMessageBody,
        string? expectedSnsTopicArn
    )
    {
        if (string.IsNullOrWhiteSpace(rawMessageBody))
        {
            return SnsSqsNotificationParseResult.Invalid("The SQS message body is empty.");
        }

        try
        {
            using var document = JsonDocument.Parse(rawMessageBody);
            var root = document.RootElement;
            var eventJson = rawMessageBody;
            string? snsTopicArn = null;

            // Standard SNS -> SQS delivery wraps the original JSON string in a
            // "Message" field. Raw message delivery can be enabled later, so raw
            // CloudNotificationEvent payloads are supported as well.
            if (root.ValueKind == JsonValueKind.Object &&
                root.TryGetProperty("Message", out var messageProperty) &&
                messageProperty.ValueKind == JsonValueKind.String)
            {
                eventJson = messageProperty.GetString() ?? string.Empty;

                if (root.TryGetProperty("TopicArn", out var topicProperty) &&
                    topicProperty.ValueKind == JsonValueKind.String)
                {
                    snsTopicArn = topicProperty.GetString();
                }

                if (!string.IsNullOrWhiteSpace(expectedSnsTopicArn) &&
                    !string.Equals(
                        expectedSnsTopicArn,
                        snsTopicArn,
                        StringComparison.Ordinal
                    ))
                {
                    return SnsSqsNotificationParseResult.Invalid(
                        "The SNS topic ARN does not match the configured expected topic."
                    );
                }
            }

            var notificationEvent = JsonSerializer.Deserialize<CloudNotificationEvent>(
                eventJson,
                JsonOptions
            );

            if (notificationEvent is null || !IsValid(notificationEvent))
            {
                return SnsSqsNotificationParseResult.Invalid(
                    "The SQS message does not contain a valid AutoCare notification event."
                );
            }

            return SnsSqsNotificationParseResult.Success(notificationEvent, snsTopicArn);
        }
        catch (JsonException)
        {
            return SnsSqsNotificationParseResult.Invalid(
                "The SQS message is not valid JSON."
            );
        }
    }

    // Purpose:
    // Applies defensive validation to a deserialized cloud notification event before database use.
    //
    // Process:
    // Checks identifiers, timestamps, recipient/title/message lengths, enum values, and consistent related-entity fields.
    //
    // Returns:
    // Returns true only when the event is safe to process.
    private static bool IsValid(CloudNotificationEvent notificationEvent)
    {
        return notificationEvent.EventId != Guid.Empty &&
               notificationEvent.OccurredAt != default &&
               !string.IsNullOrWhiteSpace(notificationEvent.RecipientUserId) &&
               notificationEvent.RecipientUserId.Length <= 450 &&
               Enum.IsDefined(notificationEvent.NotificationType) &&
               !string.IsNullOrWhiteSpace(notificationEvent.Title) &&
               notificationEvent.Title.Length <= 150 &&
               !string.IsNullOrWhiteSpace(notificationEvent.Message) &&
               notificationEvent.Message.Length <= 1000 &&
               notificationEvent.RelatedEntityType.HasValue ==
               notificationEvent.RelatedEntityId.HasValue &&
               (!notificationEvent.RelatedEntityType.HasValue ||
                Enum.IsDefined(notificationEvent.RelatedEntityType.Value));
    }
}

// Type overview:
// Immutable parser result that contains either a validated notification event or a safe reason the message was rejected.
public sealed record SnsSqsNotificationParseResult(
    bool Succeeded,
    CloudNotificationEvent? NotificationEvent,
    string? SnsTopicArn,
    string? Error
)
{
    // Purpose:
    // Creates a successful parser result for a validated notification event.
    //
    // Process:
    // Stores the event and optional source SNS topic ARN with no error.
    //
    // Returns:
    // Returns a succeeded result.
    public static SnsSqsNotificationParseResult Success(
        CloudNotificationEvent notificationEvent,
        string? snsTopicArn
    ) => new(true, notificationEvent, snsTopicArn, null);

    // Purpose:
    // Creates a failed parser result for malformed or untrusted queue content.
    //
    // Process:
    // Stores the safe diagnostic message while leaving event data empty.
    //
    // Returns:
    // Returns a failed result.
    public static SnsSqsNotificationParseResult Invalid(string error) =>
        new(false, null, null, error);
}
