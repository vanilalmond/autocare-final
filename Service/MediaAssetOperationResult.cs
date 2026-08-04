namespace AutoCare.Services;

// Type overview:
// Represents a media operation outcome containing either a successful value or a stable media
// failure code.
public sealed class MediaAssetOperationResult<T>
{
    // Purpose:
    // Initializes MediaAssetOperationResult and retains the injected dependencies required to
    // perform its work. Represents a media operation outcome containing either a successful
    // value or a stable media failure code.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates MediaAssetOperationResult.
    //
    // Inputs:
    // - succeeded: The Boolean value that controls or filters the succeeded state.
    // - value: The successful value to store in the operation result.
    // - failure: The stable service-layer failure value to place in the operation result.
    //
    // Process:
    // 1. Stores dependencies supplied by ASP.NET Core dependency injection so later
    // operations can reuse the configured database, Identity, notification, email, logging,
    // or storage components.
    //
    // Returns:
    // - A fully initialized MediaAssetOperationResult instance ready to execute service
    // operations.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private MediaAssetOperationResult(bool succeeded, T? value, MediaAssetFailure failure)
    {
        Succeeded = succeeded;
        Value = value;
        Failure = failure;
    }

    // Indicates whether the operation completed successfully and a usable result value is available.
    public bool Succeeded { get; }

    // Contains the successful operation value; it is null when the operation failed.
    public T? Value { get; }

    // Contains the stable business failure code when the operation did not succeed.
    public MediaAssetFailure Failure { get; }

    // Purpose:
    // Creates a successful media-operation result containing the returned value and
    // MediaAssetFailure.None.
    //
    // Called by:
    // Other service methods that need to construct a consistent MediaAssetOperationResult
    // outcome.
    //
    // Inputs:
    // - value: The successful value to store in the operation result.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by the caller without
    // changing unrelated application state.
    //
    // Returns:
    // - A MediaAssetOperationResult<T> representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static MediaAssetOperationResult<T> Success(T value) =>
        new(true, value, MediaAssetFailure.None);

    // Purpose:
    // Creates a failed media-operation result containing the supplied MediaAssetFailure and
    // no value.
    //
    // Called by:
    // Other service methods that need to construct a consistent MediaAssetOperationResult
    // outcome.
    //
    // Inputs:
    // - failure: The stable service-layer failure value to place in the operation result.
    //
    // Process:
    // 1. Performs the focused calculation or transformation required by the caller without
    // changing unrelated application state.
    //
    // Returns:
    // - A MediaAssetOperationResult<T> representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static MediaAssetOperationResult<T> Failed(MediaAssetFailure failure) =>
        new(false, default, failure);
}
