using AutoCare.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace AutoCare.Infrastructure;

// Publishes an SNS-ready event only after EF Core reports that the in-app
// notification was saved successfully. SNS is disabled by default, so local
// work remains fully offline until a later AWS configuration step.
// Type overview:
// Entity Framework interceptor that captures newly added notifications and publishes cloud events after the database transaction succeeds.
public sealed class NotificationPublishSaveChangesInterceptor
    : SaveChangesInterceptor
{
    private readonly ICloudNotificationPublisher _publisher;
    private readonly ILogger<NotificationPublishSaveChangesInterceptor> _logger;
    private readonly ICloudNotificationPublishSuppressor _suppressor;
    private readonly List<CloudNotificationEvent> _pendingEvents = [];

    // Purpose:
    // Initializes NotificationPublishSaveChangesInterceptor and stores the cloud publisher, logger, and suppression guard used around committed notifications.
    //
    // Process:
    // The constructor performs dependency assignment only; operational work is deferred until a page handler, service method, interceptor callback, or worker operation is invoked.
    //
    // Returns:
    // Returns a ready NotificationPublishSaveChangesInterceptor instance created by dependency injection.
    public NotificationPublishSaveChangesInterceptor(
        ICloudNotificationPublisher publisher,
        ILogger<NotificationPublishSaveChangesInterceptor> logger,
        ICloudNotificationPublishSuppressor suppressor
    )
    {
        _publisher = publisher;
        _logger = logger;
        _suppressor = suppressor;
    }

    // Purpose:
    // Captures new in-app notifications before they are committed so corresponding cloud events can be published afterward.
    //
    // Process:
    // Skips capture when suppression is active and snapshots only newly added notification data required by the transport event.
    //
    // Returns:
    // Returns the original interception result.
    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default
    )
    {
        CaptureNewNotifications(eventData.Context);
        return ValueTask.FromResult(result);
    }

    // Purpose:
    // Publishes captured notification events after the database save succeeds.
    //
    // Process:
    // Avoids publishing uncommitted data, sends each event through the publisher, logs individual failures without rolling back the already committed transaction, and clears captured state.
    //
    // Returns:
    // Returns the original number of saved entries.
    public override async ValueTask<int> SavedChangesAsync(
        SaveChangesCompletedEventData eventData,
        int result,
        CancellationToken cancellationToken = default
    )
    {
        try
        {
            // Step: Process each returned item independently so one collection can be handled in a predictable sequence.
            foreach (var notificationEvent in _pendingEvents)
            {
                await _publisher.PublishAsync(
                    notificationEvent,
                    cancellationToken
                );
            }
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception exception)
        {
            // The publisher is already best-effort, but retain this safeguard
            // so cloud delivery can never undo a persisted booking/payment/etc.
            _logger.LogError(
                exception,
                "A cloud notification dispatch failed after data was saved."
            );
        }
        finally
        {
            _pendingEvents.Clear();
        }

        return result;
    }

    // Purpose:
    // Discards captured events when Entity Framework fails to save the source notifications.
    //
    // Process:
    // Prevents publication of events that do not correspond to committed database rows.
    //
    // Returns:
    // Returns a completed task.
    public override Task SaveChangesFailedAsync(
        DbContextErrorEventData eventData,
        CancellationToken cancellationToken = default
    )
    {
        _pendingEvents.Clear();
        return Task.CompletedTask;
    }

    // Purpose:
    // Snapshots newly added in-app notifications into transport-safe cloud events.
    //
    // Process:
    // Reads added entries from the change tracker, copies identifiers and bounded message fields, and preserves related-entity metadata.
    //
    // Returns:
    // Updates the interceptor event buffer without network I/O.
    private void CaptureNewNotifications(DbContext? context)
    {
        if (context is null || _suppressor.IsSuppressed)
        {
            return;
        }

        // Step: Process each returned item independently so one collection can be handled in a predictable sequence.
        foreach (var entry in context.ChangeTracker
            .Entries<InAppNotification>()
            .Where(entry => entry.State == EntityState.Added))
        {
            var notification = entry.Entity;

            if (_pendingEvents.Any(existing =>
                existing.EventId == notification.InAppNotificationId))
            {
                continue;
            }

            _pendingEvents.Add(new CloudNotificationEvent(
                notification.InAppNotificationId,
                notification.CreatedAt,
                notification.RecipientUserId,
                notification.NotificationType,
                notification.Title,
                notification.Message,
                notification.RelatedEntityType,
                notification.RelatedEntityId
            ));
        }
    }
}
