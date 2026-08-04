using AutoCare.DTOs.RepairRecommendations;
using AutoCare.Models;
using AutoCare.Models.Enums;

namespace AutoCare.Services;

// Type overview:
// Lists expected failures for repair-recommendation workflows.
// Callers use these values to translate expected outcomes into controlled user or API responses.
public enum RepairRecommendationFailure
{
    // No failure occurred; the operation completed successfully.
    None,
    // The required booking record could not be found.
    BookingNotFound,
    // Represents the expected failure condition: booking not assigned to mechanic.
    BookingNotAssignedToMechanic,
    // The booking service centre value was not supplied but is required for this operation.
    BookingServiceCentreRequired,
    // Represents the expected failure condition: booking not in progress.
    BookingNotInProgress,
    // Represents the expected failure condition: no recommendation items.
    NoRecommendationItems,
    // The supplied repair item type value does not satisfy the workflow rules.
    InvalidRepairItemType,
    // The part value was not supplied but is required for this operation.
    PartRequired,
    // Represents the expected failure condition: part quantity must be whole.
    PartQuantityMustBeWhole,
    // Represents the expected failure condition: part not allowed for item type.
    PartNotAllowedForItemType,
    // Represents the expected failure condition: part unavailable at service centre.
    PartUnavailableAtServiceCentre,
    // The supplied recommendation total value does not satisfy the workflow rules.
    InvalidRecommendationTotal,
    // The required recommendation record could not be found.
    RecommendationNotFound,
    // The current workflow state does not allow the booking change recommendation operation.
    BookingCannotChangeRecommendation,
    // The current workflow state does not allow the recommendation be cancelled operation.
    RecommendationCannotBeCancelled,
    // The supplied customer decision value does not satisfy the workflow rules.
    InvalidCustomerDecision,
    // The rejection reason value was not supplied but is required for this operation.
    RejectionReasonRequired,
    // Represents the expected failure condition: recommendation already decided.
    RecommendationAlreadyDecided,
    // The supplied part reservation data value does not satisfy the workflow rules.
    InvalidPartReservationData,
    // A part reservation with the same unique value already exists.
    PartReservationAlreadyExists,
    // Represents the expected failure condition: part not in service centre inventory.
    PartNotInServiceCentreInventory,
    // Represents the expected failure condition: part inactive.
    PartInactive,
    // Represents the expected failure condition: insufficient part stock.
    InsufficientPartStock,
    // Represents the expected failure condition: inventory reservation unavailable.
    InventoryReservationUnavailable
}

// Type overview:
// Represents the outcome of the repair recommendation workflow without using exceptions for
// expected business failures.
public sealed class RepairRecommendationResult
{
    // Contains the recommendation value used or returned by this service-layer type.
    public AdditionalRepairRecommendation? Recommendation { get; private init; }

    // Contains the stable business failure code when the operation did not succeed.
    public RepairRecommendationFailure Failure { get; private init; }

    // Indicates whether the operation completed successfully and a usable result value is available.
    public bool Succeeded =>
        Failure == RepairRecommendationFailure.None &&
        Recommendation is not null;

    // Purpose:
    // Creates a successful operation result containing the completed workflow value and a
    // no-failure status.
    //
    // Called by:
    // Other service methods that need to construct a consistent RepairRecommendationResult
    // outcome.
    //
    // Inputs:
    // - recommendation: The recommendation value required by this operation.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A RepairRecommendationResult representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static RepairRecommendationResult Success(
        AdditionalRepairRecommendation recommendation
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new RepairRecommendationResult
        {
            Recommendation = recommendation,
            Failure = RepairRecommendationFailure.None
        };
    }

    // Purpose:
    // Creates a failed operation result containing the supplied stable business failure code
    // and no successful value.
    //
    // Called by:
    // Other service methods that need to construct a consistent RepairRecommendationResult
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
    // - A RepairRecommendationResult representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static RepairRecommendationResult Failed(
        RepairRecommendationFailure failure
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new RepairRecommendationResult
        {
            Failure = failure
        };
    }
}

// Type overview:
// Represents the outcome of the repair recommendation read workflow without using exceptions
// for expected business failures.
public sealed class RepairRecommendationReadResult<T>
{
    // Contains the data value used or returned by this service-layer type.
    public T? Data { get; private init; }

    // Contains the stable business failure code when the operation did not succeed.
    public RepairRecommendationFailure Failure { get; private init; }

    // Indicates whether the operation completed successfully and a usable result value is available.
    public bool Succeeded => Failure == RepairRecommendationFailure.None;

    // Purpose:
    // Creates a successful operation result containing the completed workflow value and a
    // no-failure status.
    //
    // Called by:
    // Other service methods that need to construct a consistent
    // RepairRecommendationReadResult outcome.
    //
    // Inputs:
    // - data: The data value required by this operation.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A RepairRecommendationReadResult<T> representing either the successful workflow value
    // or a stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static RepairRecommendationReadResult<T> Success(T data)
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new RepairRecommendationReadResult<T>
        {
            Data = data,
            Failure = RepairRecommendationFailure.None
        };
    }

    // Purpose:
    // Creates a failed operation result containing the supplied stable business failure code
    // and no successful value.
    //
    // Called by:
    // Other service methods that need to construct a consistent
    // RepairRecommendationReadResult outcome.
    //
    // Inputs:
    // - failure: The stable service-layer failure value to place in the operation result.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A RepairRecommendationReadResult<T> representing either the successful workflow value
    // or a stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static RepairRecommendationReadResult<T> Failed(
        RepairRecommendationFailure failure
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new RepairRecommendationReadResult<T>
        {
            Failure = failure
        };
    }
}

// Type overview:
// Defines mechanic and customer repair-recommendation operations.
// Implementations should keep HTTP concerns in controllers and return stable domain results for
// expected business-rule failures.
public interface IRepairRecommendationService
{
    // Purpose:
    // Retrieves repair recommendations for a booking after confirming that the booking is
    // assigned to the mechanic.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IRepairRecommendationService contract; normally implemented by
    // RepairRecommendationService.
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
    // - A Task<RepairRecommendationReadResult< IReadOnlyList<AdditionalRepairRecommendation>
    // >> representing either the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<RepairRecommendationReadResult<
        IReadOnlyList<AdditionalRepairRecommendation>
    >> GetMechanicBookingRecommendationsAsync(
        Guid bookingId,
        string mechanicUserId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Retrieves active parts and available quantities at the assigned booking’s service
    // centre for recommendation creation.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IRepairRecommendationService contract; normally implemented by
    // RepairRecommendationService.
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
    // - A Task<RepairRecommendationReadResult<
    // IReadOnlyList<AvailableServiceCentrePartResponse> >> representing either the successful
    // workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<RepairRecommendationReadResult<
        IReadOnlyList<AvailableServiceCentrePartResponse>
    >> GetAvailablePartsForMechanicAsync(
        Guid bookingId,
        string mechanicUserId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Creates a repair recommendation and requested part items after validating mechanic
    // access, booking state, part data, and estimated totals.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IRepairRecommendationService contract; normally implemented by
    // RepairRecommendationService.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - mechanicUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - request: The request DTO containing values submitted by the controller or calling
    // workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<RepairRecommendationResult> representing either the successful workflow value
    // or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<RepairRecommendationResult> CreateForMechanicAsync(
        Guid bookingId,
        string mechanicUserId,
        CreateRepairRecommendationRequest request,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Cancels a pending mechanic recommendation and records the cancellation reason when the
    // current state permits it.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IRepairRecommendationService contract; normally implemented by
    // RepairRecommendationService.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - recommendationId: The unique identifier of the recommendation record involved in the
    // operation.
    // - mechanicUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - request: The request DTO containing values submitted by the controller or calling
    // workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<RepairRecommendationResult> representing either the successful workflow value
    // or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<RepairRecommendationResult> CancelForMechanicAsync(
        Guid bookingId,
        Guid recommendationId,
        string mechanicUserId,
        CancelRepairRecommendationRequest request,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Retrieves repair recommendations belonging to the authenticated customer across their
    // bookings.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IRepairRecommendationService contract; normally implemented by
    // RepairRecommendationService.
    //
    // Inputs:
    // - customerUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - status: An optional status filter or the requested workflow status.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - An asynchronous IReadOnlyList<AdditionalRepairRecommendation> value used by the
    // calling controller, background task, or service.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<IReadOnlyList<AdditionalRepairRecommendation>>
        GetCustomerRecommendationsAsync(
            string customerUserId,
            AdditionalRepairRecommendationStatus? status,
            CancellationToken cancellationToken = default
        );

    // Purpose:
    // Retrieves one recommendation after enforcing customer ownership.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IRepairRecommendationService contract; normally implemented by
    // RepairRecommendationService.
    //
    // Inputs:
    // - recommendationId: The unique identifier of the recommendation record involved in the
    // operation.
    // - customerUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - An asynchronous AdditionalRepairRecommendation? value used by the calling controller,
    // background task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdditionalRepairRecommendation?> GetCustomerRecommendationAsync(
        Guid recommendationId,
        string customerUserId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Records a customer approval or rejection and reserves required stock atomically when
    // the recommendation is approved.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IRepairRecommendationService contract; normally implemented by
    // RepairRecommendationService.
    //
    // Inputs:
    // - recommendationId: The unique identifier of the recommendation record involved in the
    // operation.
    // - customerUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - request: The request DTO containing values submitted by the controller or calling
    // workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<RepairRecommendationResult> representing either the successful workflow value
    // or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<RepairRecommendationResult> SubmitCustomerDecisionAsync(
        Guid recommendationId,
        string customerUserId,
        CustomerRepairDecisionRequest request,
        CancellationToken cancellationToken = default
    );
}
