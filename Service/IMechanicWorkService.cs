using AutoCare.Models;
using AutoCare.Models.Enums;

namespace AutoCare.Services;

// Type overview:
// Lists expected failures for mechanic work operations.
// Callers use these values to translate expected outcomes into controlled user or API responses.
public enum MechanicWorkFailure
{
    // No failure occurred; the operation completed successfully.
    None,
    // The required assigned booking record could not be found.
    AssignedBookingNotFound,
    // The supplied work notes value does not satisfy the workflow rules.
    InvalidWorkNotes,
    // The current workflow state does not allow the booking be started operation.
    BookingCannotBeStarted,
    // Represents the expected failure condition: booking not in progress.
    BookingNotInProgress,
    // The current workflow state does not allow the booking be completed operation.
    BookingCannotBeCompleted,
    // Represents the expected failure condition: part reservation not available.
    PartReservationNotAvailable,
    // Represents the expected failure condition: inventory unavailable.
    InventoryUnavailable
}

// Type overview:
// Represents the outcome of the mechanic work workflow without using exceptions for expected
// business failures.
public sealed class MechanicWorkOperationResult
{
    // Contains the booking produced or changed by the operation; it is null on failure.
    public ServiceBooking? Booking { get; private init; }

    // Contains the stable business failure code when the operation did not succeed.
    public MechanicWorkFailure Failure { get; private init; }

    // Indicates whether the operation completed successfully and a usable result value is available.
    public bool Succeeded =>
        Failure == MechanicWorkFailure.None &&
        Booking is not null;

    // Purpose:
    // Creates a successful operation result containing the completed workflow value and a
    // no-failure status.
    //
    // Called by:
    // Other service methods that need to construct a consistent MechanicWorkOperationResult
    // outcome.
    //
    // Inputs:
    // - booking: The booking entity being mapped, validated, or changed.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A MechanicWorkOperationResult representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static MechanicWorkOperationResult Success(
        ServiceBooking booking
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new MechanicWorkOperationResult
        {
            Booking = booking,
            Failure = MechanicWorkFailure.None
        };
    }

    // Purpose:
    // Creates a failed operation result containing the supplied stable business failure code
    // and no successful value.
    //
    // Called by:
    // Other service methods that need to construct a consistent MechanicWorkOperationResult
    // outcome.
    //
    // Inputs:
    // - failure: The stable service-layer failure value to place in the operation result.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A MechanicWorkOperationResult representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static MechanicWorkOperationResult Failed(
        MechanicWorkFailure failure
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new MechanicWorkOperationResult
        {
            Failure = failure
        };
    }
}

// Type overview:
// Carries one page of mechanic assigned bookings records together with pagination metadata.
public sealed class MechanicAssignedBookingsPage
{
    // Contains the records included in the current page.
    public IReadOnlyList<ServiceBooking> Items { get; init; }
        = Array.Empty<ServiceBooking>();

    // Contains the one-based page number represented by this result.
    public int PageNumber { get; init; }

    // Contains the maximum number of records requested for this page.
    public int PageSize { get; init; }

    // Contains the total number of matching records before pagination is applied.
    public int TotalCount { get; init; }
}

// Type overview:
// Defines mechanic work-list, work-start, progress, and completion operations.
// Implementations should keep HTTP concerns in controllers and return stable domain results for
// expected business-rule failures.
public interface IMechanicWorkService
{
    // Purpose:
    // Retrieves active bookings assigned to the authenticated mechanic with the details
    // needed by the mechanic work queue.
    //
    // Called by:
    // Controllers, background processors, or other services through the IMechanicWorkService
    // contract; normally implemented by MechanicWorkService.
    //
    // Inputs:
    // - mechanicUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - status: An optional status filter or the requested workflow status.
    // - pageNumber: A pagination value controlling which records are returned and how many
    // records appear in the page.
    // - pageSize: A pagination value controlling which records are returned and how many
    // records appear in the page.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - An asynchronous MechanicAssignedBookingsPage value used by the calling controller,
    // background task, or service.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<MechanicAssignedBookingsPage> GetMyAssignedBookingsAsync(
        string mechanicUserId,
        BookingStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Retrieves one booking after confirming that it is assigned to the authenticated
    // mechanic.
    //
    // Called by:
    // Controllers, background processors, or other services through the IMechanicWorkService
    // contract; normally implemented by MechanicWorkService.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - mechanicUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - An asynchronous ServiceBooking? value used by the calling controller, background
    // task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<ServiceBooking?> GetAssignedBookingAsync(
        Guid bookingId,
        string mechanicUserId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Moves an assigned booking into in-progress state after validating the mechanic
    // assignment and current booking status.
    //
    // Called by:
    // Controllers, background processors, or other services through the IMechanicWorkService
    // contract; normally implemented by MechanicWorkService.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - mechanicUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - notes: The notes value required by this operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<MechanicWorkOperationResult> representing either the successful workflow value
    // or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<MechanicWorkOperationResult> StartAsync(
        Guid bookingId,
        string mechanicUserId,
        string? notes,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Adds a mechanic progress update to an in-progress booking and notifies the customer of
    // the latest work status.
    //
    // Called by:
    // Controllers, background processors, or other services through the IMechanicWorkService
    // contract; normally implemented by MechanicWorkService.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - mechanicUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - notes: The notes value required by this operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<MechanicWorkOperationResult> representing either the successful workflow value
    // or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<MechanicWorkOperationResult> AddProgressAsync(
        Guid bookingId,
        string mechanicUserId,
        string? notes,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Completes mechanic work, validates completion details, deducts reserved parts, updates
    // booking state, and notifies the customer.
    //
    // Called by:
    // Controllers, background processors, or other services through the IMechanicWorkService
    // contract; normally implemented by MechanicWorkService.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - mechanicUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - notes: The notes value required by this operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<MechanicWorkOperationResult> representing either the successful workflow value
    // or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<MechanicWorkOperationResult> CompleteAsync(
        Guid bookingId,
        string mechanicUserId,
        string? notes,
        CancellationToken cancellationToken = default
    );
}
