namespace AutoCare.Infrastructure;

// Prevents an SQS-consumed cloud event from being published back to SNS when the
// worker materializes a missing in-app notification. AsyncLocal keeps suppression
// limited to the current asynchronous execution flow.
// Type overview:
// Async-flow-aware guard that temporarily prevents notification publishing during operations such as SQS materialization.
public sealed class CloudNotificationPublishSuppressor
    : ICloudNotificationPublishSuppressor
{
    private readonly AsyncLocal<int> _suppressionDepth = new();

    // Whether the current asynchronous flow is inside one or more notification-publishing suppression scopes.
    public bool IsSuppressed => _suppressionDepth.Value > 0;

    // Purpose:
    // Begins a nested async-flow notification-publishing suppression scope.
    //
    // Process:
    // Increments the AsyncLocal depth and returns a disposable guard that will decrement it exactly once.
    //
    // Returns:
    // Returns an IDisposable scope for use with using statements.
    public IDisposable Suppress()
    {
        _suppressionDepth.Value++;
        return new Scope(this);
    }

    // Type overview:
    // Disposable suppression scope that restores the previous notification-publishing state when processing leaves the guarded block.
    private sealed class Scope : IDisposable
    {
        private CloudNotificationPublishSuppressor? _owner;

        // Purpose:
        // Initializes Scope and stores the dependencies required by this component.
        //
        // Process:
        // The constructor performs dependency assignment only; operational work is deferred until a page handler, service method, interceptor callback, or worker operation is invoked.
        //
        // Returns:
        // Returns a ready Scope instance created by dependency injection.
        public Scope(CloudNotificationPublishSuppressor owner)
        {
            _owner = owner;
        }

        // Purpose:
        // Ends one suppression scope safely and idempotently.
        //
        // Process:
        // Prevents double disposal, decrements the owner depth, and never allows the depth to become negative.
        //
        // Returns:
        // Completes suppression-state restoration.
        public void Dispose()
        {
            var owner = Interlocked.Exchange(ref _owner, null);
            if (owner is not null && owner._suppressionDepth.Value > 0)
            {
                owner._suppressionDepth.Value--;
            }
        }
    }
}
