namespace AutoCare.Infrastructure;

// Type overview:
// Application abstraction for publishing notification events to the configured cloud messaging transport.
public interface ICloudNotificationPublisher
{
    Task PublishAsync(
        CloudNotificationEvent notificationEvent,
        CancellationToken cancellationToken = default
    );
}
