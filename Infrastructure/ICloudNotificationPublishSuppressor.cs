namespace AutoCare.Infrastructure;

// Type overview:
// Abstraction that exposes whether publishing is suppressed and creates a disposable suppression scope.
public interface ICloudNotificationPublishSuppressor
{
    bool IsSuppressed { get; }

    IDisposable Suppress();
}
