using Amazon.Runtime;
using Amazon.SQS;
using Amazon.SQS.Model;
using AutoCare.Configuration;
using AutoCare.Data;
using AutoCare.Infrastructure;
using AutoCare.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Diagnostics;

namespace AutoCare.Workers;


// Type overview:
// Long-running background worker that receives SNS-wrapped events from SQS and idempotently materializes them as in-app notifications.
public sealed class SqsNotificationWorker : BackgroundService
{
    private static readonly ActivitySource ActivitySource =
        new("AutoCare.Notifications.Sqs");

    private readonly IOptions<SqsNotificationOptions> _options;
    private readonly IAmazonSqsClientFactory _clientFactory;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<SqsNotificationWorker> _logger;

    // Purpose:
    // Initializes SqsNotificationWorker and stores SQS options, client factory, scoped-service factory, and worker logger.
    //
    // Process:
    // The constructor performs dependency assignment only; operational work is deferred until a page handler, service method, interceptor callback, or worker operation is invoked.
    //
    // Returns:
    // Returns a ready SqsNotificationWorker instance created by dependency injection.
    public SqsNotificationWorker(
        IOptions<SqsNotificationOptions> options,
        IAmazonSqsClientFactory clientFactory,
        IServiceScopeFactory scopeFactory,
        ILogger<SqsNotificationWorker> logger
    )
    {
        _options = options;
        _clientFactory = clientFactory;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    // Purpose:
    // Runs the hosted SQS polling loop for cloud notification events.
    //
    // Process:
    // Exits when disabled, creates the configured client, long-polls until cancellation, processes each received message, distinguishes cancellation from AWS/client/unexpected failures, and waits before retrying transient failures.
    //
    // Returns:
    // Completes when the host requests shutdown or the disabled configuration causes an early exit.
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        var options = _options.Value;

        // Step: Respect the feature toggle so this optional infrastructure component can be disabled safely.
        if (!options.Enabled)
        {
            _logger.LogInformation(
                "SQS notification worker is disabled. Set Sqs:Enabled only after the queue, SNS subscription, and IAM role are configured."
            );
            return;
        }

        // Step: Create and dispose the configured AWS client for the lifetime of the worker operation.
        using var client = _clientFactory.CreateClient();

        _logger.LogInformation(
            "SQS notification worker started. QueueUrl: {QueueUrl}",
            options.QueueUrl
        );

        // Step: Continue long polling until the host signals application shutdown through the cancellation token.
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {


                // Step: Call the configured AWS SDK client with cancellation and provider-specific request settings.
                var response = await client.ReceiveMessageAsync(
                    new ReceiveMessageRequest
                    {
                        QueueUrl = options.QueueUrl,
                        MaxNumberOfMessages = options.MaxNumberOfMessages,
                        WaitTimeSeconds = options.WaitTimeSeconds,
                        VisibilityTimeout = options.VisibilityTimeoutSeconds
                    },
                    stoppingToken
                );

                // Step: Process each returned item independently so one collection can be handled in a predictable sequence.
                foreach (var message in response.Messages ?? [])
                {
                    await ProcessMessageAsync(client, message, options, stoppingToken);
                }


            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (AmazonServiceException exception)
            {
                _logger.LogError(
                    exception,
                    "SQS service call failed. The worker will retry after {FailureDelaySeconds} seconds.",
                    options.FailureDelaySeconds
                );
                await DelayAfterFailureAsync(options, stoppingToken);
            }
            catch (AmazonClientException exception)
            {
                _logger.LogError(
                    exception,
                    "SQS client call failed. The worker will retry after {FailureDelaySeconds} seconds.",
                    options.FailureDelaySeconds
                );
                await DelayAfterFailureAsync(options, stoppingToken);
            }
            catch (Exception exception)
            {
                _logger.LogError(
                    exception,
                    "Unexpected SQS notification worker failure. The worker will retry after {FailureDelaySeconds} seconds.",
                    options.FailureDelaySeconds
                );
                await DelayAfterFailureAsync(options, stoppingToken);
            }
        }

        _logger.LogInformation("SQS notification worker stopped.");
    }

    // Purpose:
    // Processes one SQS message and decides whether it should be deleted or left for retry.
    //
    // Process:
    // Creates trace context, parses and validates the SNS event, discards permanently malformed messages, materializes valid notifications idempotently, preserves retryable failures, logs invalid recipients, and deletes completed/discarded messages.
    //
    // Returns:
    // Completes after the message is handled according to its outcome.
    private async Task ProcessMessageAsync(
        IAmazonSQS client,
        Message message,
        SqsNotificationOptions options,
        CancellationToken cancellationToken
    )
    {
        // Step: Create a trace span so this operation can be correlated across application and cloud telemetry.
        using var activity = ActivitySource.StartActivity("sqs.process_notification");
        activity?.SetTag("messaging.system", "aws.sqs");
        activity?.SetTag("messaging.destination.name", options.QueueUrl);
        activity?.SetTag("messaging.message.id", message.MessageId);

        var parsed = SnsSqsNotificationParser.Parse(
            message.Body,
            options.ExpectedSnsTopicArn
        );

        if (!parsed.Succeeded)
        {
            // A malformed message will not become valid after retrying. Delete it
            // so it cannot consume queue capacity or loop indefinitely.
            _logger.LogWarning(
                "Discarding malformed SQS notification message. SqsMessageId: {SqsMessageId}; Reason: {Reason}",
                message.MessageId,
                parsed.Error
            );
            await DeleteMessageAsync(client, message, options, cancellationToken);
            return;
        }

        var notificationEvent = parsed.NotificationEvent!;
        activity?.SetTag("autocare.notification.event_id", notificationEvent.EventId);
        activity?.SetTag("autocare.notification.type", notificationEvent.NotificationType.ToString());

        // Step: Await the dependent operation before deciding the next workflow state.
        var processingResult = await EnsureInAppNotificationAsync(
            notificationEvent,
            cancellationToken
        );

        if (processingResult == NotificationProcessingResult.Retry)
        {
            _logger.LogWarning(
                "SQS notification processing will be retried. SqsMessageId: {SqsMessageId}; NotificationEventId: {NotificationEventId}",
                message.MessageId,
                notificationEvent.EventId
            );
            return;
        }

        if (processingResult == NotificationProcessingResult.InvalidRecipient)
        {
            _logger.LogError(
                "Discarding notification with an unknown recipient. SqsMessageId: {SqsMessageId}; NotificationEventId: {NotificationEventId}; RecipientUserId: {RecipientUserId}",
                message.MessageId,
                notificationEvent.EventId,
                notificationEvent.RecipientUserId
            );
        }

        await DeleteMessageAsync(client, message, options, cancellationToken);
    }

    // Purpose:
    // Idempotently creates the in-app notification represented by one cloud event.
    //
    // Process:
    // Creates a scoped DbContext, suppresses re-publication, checks for an existing event ID, validates the recipient, inserts the notification, saves, and classifies database/provider failures as retryable where appropriate.
    //
    // Returns:
    // Returns Completed, InvalidRecipient, or Retry.
    private async Task<NotificationProcessingResult> EnsureInAppNotificationAsync(
        CloudNotificationEvent notificationEvent,
        CancellationToken cancellationToken
    )
    {
        try
        {
            // Step: Create an isolated dependency-injection scope for services that must not live for the entire background-worker lifetime.
            using var scope = _scopeFactory.CreateScope();
            var context = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
            var suppressor = scope.ServiceProvider.GetRequiredService<
                ICloudNotificationPublishSuppressor
            >();

            // Step: Query or update the primary database through Entity Framework using the current cancellation token.
            var alreadyExists = await context.InAppNotifications
                .AsNoTracking()
                .AnyAsync(
                    notification => notification.InAppNotificationId == notificationEvent.EventId,
                    cancellationToken
                );

            // Step: Preserve idempotency by recognizing work that was completed during an earlier delivery attempt.
            if (alreadyExists)
            {
                _logger.LogInformation(
                    "SQS notification was already materialized. NotificationEventId: {NotificationEventId}",
                    notificationEvent.EventId
                );
                return NotificationProcessingResult.Completed;
            }

            // Step: Query or update the primary database through Entity Framework using the current cancellation token.
            var recipientExists = await context.Users
                .AsNoTracking()
                .AnyAsync(
                    user => user.Id == notificationEvent.RecipientUserId,
                    cancellationToken
                );

            // Step: Verify the target user exists before inserting a notification that references the Identity table.
            if (!recipientExists)
            {
                return NotificationProcessingResult.InvalidRecipient;
            }

            // Step: Register the new entity with Entity Framework so it is inserted during the next save.
            context.InAppNotifications.Add(new InAppNotification
            {
                InAppNotificationId = notificationEvent.EventId,
                RecipientUserId = notificationEvent.RecipientUserId,
                NotificationType = notificationEvent.NotificationType,
                Title = notificationEvent.Title.Trim(),
                Message = notificationEvent.Message.Trim(),
                RelatedEntityType = notificationEvent.RelatedEntityType,
                RelatedEntityId = notificationEvent.RelatedEntityId,
                CreatedAt = notificationEvent.OccurredAt,
                IsRead = false
            });

            // An externally-triggered Lambda event is materialized in AutoCare but
            // must not enter the SNS -> SQS route a second time.
            using (suppressor.Suppress())
            {
                // Step: Persist the tracked changes as the authoritative database state before reporting success.
                await context.SaveChangesAsync(cancellationToken);
            }

            _logger.LogInformation(
                "SQS notification materialized as an in-app notification. NotificationEventId: {NotificationEventId}; RecipientUserId: {RecipientUserId}",
                notificationEvent.EventId,
                notificationEvent.RecipientUserId
            );

            return NotificationProcessingResult.Completed;
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (DbUpdateException exception)
        {
            _logger.LogWarning(
                exception,
                "Database update failed while processing an SQS notification. The message will be retried. NotificationEventId: {NotificationEventId}",
                notificationEvent.EventId
            );
            return NotificationProcessingResult.Retry;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Unexpected failure while processing an SQS notification. The message will be retried. NotificationEventId: {NotificationEventId}",
                notificationEvent.EventId
            );
            return NotificationProcessingResult.Retry;
        }
    }

    // Purpose:
    // Acknowledges a completed or permanently rejected SQS message by deleting it from the queue.
    //
    // Process:
    // Sends DeleteMessage with the queue URL and receipt handle and propagates cancellation/provider failures to the polling loop.
    //
    // Returns:
    // Completes after SQS accepts the deletion.
    private async Task DeleteMessageAsync(
        IAmazonSQS client,
        Message message,
        SqsNotificationOptions options,
        CancellationToken cancellationToken
    )
    {
        if (string.IsNullOrWhiteSpace(message.ReceiptHandle))
        {
            _logger.LogError(
                "Cannot delete an SQS message without a receipt handle. SqsMessageId: {SqsMessageId}",
                message.MessageId
            );
            return;
        }

        await client.DeleteMessageAsync(
            new DeleteMessageRequest
            {
                QueueUrl = options.QueueUrl,
                ReceiptHandle = message.ReceiptHandle
            },
            cancellationToken
        );

        _logger.LogInformation(
            "SQS notification message deleted after processing. SqsMessageId: {SqsMessageId}",
            message.MessageId
        );
    }

    // Purpose:
    // Applies the configured backoff delay after a polling or processing infrastructure failure.
    //
    // Process:
    // Creates a cancellable Task.Delay using at least a safe minimum duration.
    //
    // Returns:
    // Returns the delay task.
    private static Task DelayAfterFailureAsync(
        SqsNotificationOptions options,
        CancellationToken cancellationToken
    ) => Task.Delay(
        TimeSpan.FromSeconds(options.FailureDelaySeconds),
        cancellationToken
    );

    // Type overview:
    // Internal worker outcome used to decide whether a queue message should be deleted, retried, or discarded for an invalid recipient.
    private enum NotificationProcessingResult
    {
        // The event already existed or was materialized successfully and the queue message can be deleted.
        Completed = 1,
        // The event references a user that does not exist, so retrying will not fix it and the message can be discarded.
        InvalidRecipient = 2,
        // A transient database or infrastructure problem occurred; the message should remain in SQS for another attempt.
        Retry = 3
    }
}
