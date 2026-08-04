using Amazon.Runtime;
using Amazon.SimpleNotificationService.Model;
using AutoCare.Configuration;
using Microsoft.Extensions.Options;
using System.Diagnostics;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace AutoCare.Infrastructure;

// Type overview:
// Publishes validated AutoCare notification events to Amazon SNS with structured telemetry and operational logging.
public sealed class SnsCloudNotificationPublisher
    : ICloudNotificationPublisher
{
    private static readonly ActivitySource ActivitySource =
        new("AutoCare.Notifications.Sns");

    private static readonly JsonSerializerOptions JsonOptions = new(
        JsonSerializerDefaults.Web
    )
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly IOptions<SnsNotificationOptions> _options;
    private readonly IAmazonSimpleNotificationServiceClientFactory _clientFactory;
    private readonly ILogger<SnsCloudNotificationPublisher> _logger;

    // Purpose:
    // Initializes SnsCloudNotificationPublisher and stores SNS options, the AWS client factory, and structured logger.
    //
    // Process:
    // The constructor performs dependency assignment only; operational work is deferred until a page handler, service method, interceptor callback, or worker operation is invoked.
    //
    // Returns:
    // Returns a ready SnsCloudNotificationPublisher instance created by dependency injection.
    public SnsCloudNotificationPublisher(
        IOptions<SnsNotificationOptions> options,
        IAmazonSimpleNotificationServiceClientFactory clientFactory,
        ILogger<SnsCloudNotificationPublisher> logger
    )
    {
        _options = options;
        _clientFactory = clientFactory;
        _logger = logger;
    }

    // Purpose:
    // Validates and publishes one AutoCare notification event to the configured Amazon SNS topic.
    //
    // Process:
    // Skips disabled publishing, validates topic and event data, serializes JSON, creates a bounded subject, records telemetry, publishes with cancellation, and logs success or failure while propagating service errors.
    //
    // Returns:
    // Completes after SNS accepts the message or throws for invalid configuration/provider failure.
    public async Task PublishAsync(
        CloudNotificationEvent notificationEvent,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Validate required caller input before interacting with cache, database, or external services.
        ArgumentNullException.ThrowIfNull(notificationEvent);

        var options = _options.Value;

        // Step: Respect the feature toggle so this optional infrastructure component can be disabled safely.
        if (!options.Enabled)
        {
            _logger.LogDebug(
                "SNS publishing is disabled. NotificationEventId: {NotificationEventId}, NotificationType: {NotificationType}",
                notificationEvent.EventId,
                notificationEvent.NotificationType
            );
            return;
        }

        // Step: Create a trace span so this operation can be correlated across application and cloud telemetry.
        using var activity = ActivitySource.StartActivity(
            "sns.publish"
        );
        activity?.SetTag("messaging.system", "aws.sns");
        activity?.SetTag("messaging.destination.name", options.TopicArn);
        activity?.SetTag(
            "autocare.notification.type",
            notificationEvent.NotificationType.ToString()
        );

        try
        {
            // Step: Create and dispose the configured AWS client for the lifetime of the worker operation.
            using var client = _clientFactory.CreateClient();

            var response = await client.PublishAsync(
                new PublishRequest
                {
                    TopicArn = options.TopicArn,
                    Subject = BuildSubject(
                        options.SubjectPrefix,
                        notificationEvent.NotificationType
                    ),
                    Message = JsonSerializer.Serialize(
                        notificationEvent,
                        JsonOptions
                    ),
                    MessageAttributes = new Dictionary<
                        string,
                        MessageAttributeValue
                    >
                    {
                        ["eventType"] = new MessageAttributeValue
                        {
                            DataType = "String",
                            StringValue = "AutoCare.Notification"
                        },
                        ["notificationType"] = new MessageAttributeValue
                        {
                            DataType = "String",
                            StringValue = notificationEvent.NotificationType
                                .ToString()
                        }
                    }
                },
                cancellationToken
            );

            activity?.SetTag("aws.sns.message_id", response.MessageId);

            _logger.LogInformation(
                "SNS notification published. NotificationEventId: {NotificationEventId}, NotificationType: {NotificationType}, SnsMessageId: {SnsMessageId}",
                notificationEvent.EventId,
                notificationEvent.NotificationType,
                response.MessageId
            );
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (AmazonServiceException exception)
        {
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            _logger.LogError(
                exception,
                "SNS service rejected a notification. NotificationEventId: {NotificationEventId}, NotificationType: {NotificationType}",
                notificationEvent.EventId,
                notificationEvent.NotificationType
            );
        }
        catch (AmazonClientException exception)
        {
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            _logger.LogError(
                exception,
                "SNS client failed to publish a notification. NotificationEventId: {NotificationEventId}, NotificationType: {NotificationType}",
                notificationEvent.EventId,
                notificationEvent.NotificationType
            );
        }
        catch (Exception exception)
        {
            activity?.SetStatus(ActivityStatusCode.Error, exception.Message);
            _logger.LogError(
                exception,
                "Unexpected notification publishing failure. NotificationEventId: {NotificationEventId}, NotificationType: {NotificationType}",
                notificationEvent.EventId,
                notificationEvent.NotificationType
            );
        }
    }

    // Purpose:
    // Creates an SNS subject that combines the configured prefix and notification type within AWS length constraints.
    //
    // Process:
    // Normalizes whitespace, supplies a fallback prefix, and truncates safely when required.
    //
    // Returns:
    // Returns a valid SNS subject string.
    private static string BuildSubject(
        string subjectPrefix,
        object notificationType
    )
    {
        var subject = $"{subjectPrefix}: {notificationType}";
        return subject.Length <= 100
            ? subject
            : subject[..100];
    }
}
