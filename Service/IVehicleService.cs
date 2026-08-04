using AutoCare.DTOs.Vehicles;
using AutoCare.Models;

namespace AutoCare.Services;

// Type overview:
// Lists expected failures for customer vehicle operations.
// Callers use these values to translate expected outcomes into controlled user or API responses.
public enum VehicleOperationFailure
{
    // No failure occurred; the operation completed successfully.
    None,
    // The required vehicle record could not be found.
    VehicleNotFound,
    // A duplicate registration number prevents creation or update.
    DuplicateRegistrationNumber,
    // A duplicate vin prevents creation or update.
    DuplicateVin
}

// Type overview:
// Represents the outcome of the vehicle workflow without using exceptions for expected
// business failures.
public sealed class VehicleOperationResult
{
    // Contains the vehicle produced or changed by the operation; it is null on failure.
    public Vehicle? Vehicle { get; private init; }

    // Contains the stable business failure code when the operation did not succeed.
    public VehicleOperationFailure Failure { get; private init; }

    // Indicates whether the operation completed successfully and a usable result value is available.
    public bool Succeeded =>
        Failure == VehicleOperationFailure.None &&
        Vehicle is not null;

    // Purpose:
    // Creates a successful operation result containing the completed workflow value and a
    // no-failure status.
    //
    // Called by:
    // Other service methods that need to construct a consistent VehicleOperationResult
    // outcome.
    //
    // Inputs:
    // - vehicle: The vehicle entity being mapped or returned.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A VehicleOperationResult representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static VehicleOperationResult Success(Vehicle vehicle)
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new VehicleOperationResult
        {
            Vehicle = vehicle,
            Failure = VehicleOperationFailure.None
        };
    }

    // Purpose:
    // Creates a failed operation result containing the supplied stable business failure code
    // and no successful value.
    //
    // Called by:
    // Other service methods that need to construct a consistent VehicleOperationResult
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
    // - A VehicleOperationResult representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static VehicleOperationResult Failed(
        VehicleOperationFailure failure
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new VehicleOperationResult
        {
            Failure = failure
        };
    }
}

// Type overview:
// Defines customer-owned vehicle retrieval and maintenance operations.
// Implementations should keep HTTP concerns in controllers and return stable domain results for
// expected business-rule failures.
public interface IVehicleService
{
    // Purpose:
    // Retrieves active vehicles belonging to the specified customer account.
    //
    // Called by:
    // Controllers, background processors, or other services through the IVehicleService
    // contract; normally implemented by VehicleService.
    //
    // Inputs:
    // - ownerUserId: The authenticated application user ID used for ownership, authorization,
    // or audit attribution.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - An asynchronous IReadOnlyList<Vehicle> value used by the calling controller,
    // background task, or service.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<IReadOnlyList<Vehicle>> GetActiveVehiclesAsync(
        string ownerUserId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Retrieves one active vehicle after enforcing customer ownership.
    //
    // Called by:
    // Controllers, background processors, or other services through the IVehicleService
    // contract; normally implemented by VehicleService.
    //
    // Inputs:
    // - vehicleId: The unique identifier of the vehicle record involved in the operation.
    // - ownerUserId: The authenticated application user ID used for ownership, authorization,
    // or audit attribution.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - An asynchronous Vehicle? value used by the calling controller, background task, or
    // service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<Vehicle?> GetOwnedActiveVehicleAsync(
        Guid vehicleId,
        string ownerUserId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Defines creation of a customer-owned vehicle after registration-number and VIN
    // uniqueness validation.
    //
    // Called by:
    // Controllers, background processors, or other services through the IVehicleService
    // contract; normally implemented by VehicleService.
    //
    // Inputs:
    // - ownerUserId: The authenticated application user ID used for ownership, authorization,
    // or audit attribution.
    // - input: The normalized service input containing the values required to create or
    // update the record.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<VehicleOperationResult> representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<VehicleOperationResult> CreateAsync(
        string ownerUserId,
        VehicleInput input,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Defines updating a customer-owned active vehicle after ownership and uniqueness
    // validation.
    //
    // Called by:
    // Controllers, background processors, or other services through the IVehicleService
    // contract; normally implemented by VehicleService.
    //
    // Inputs:
    // - vehicleId: The unique identifier of the vehicle record involved in the operation.
    // - ownerUserId: The authenticated application user ID used for ownership, authorization,
    // or audit attribution.
    // - input: The normalized service input containing the values required to create or
    // update the record.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<VehicleOperationResult> representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<VehicleOperationResult> UpdateAsync(
        Guid vehicleId,
        string ownerUserId,
        VehicleInput input,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Defines soft deactivation of a customer-owned active vehicle while preserving
    // historical references.
    //
    // Called by:
    // Controllers, background processors, or other services through the IVehicleService
    // contract; normally implemented by VehicleService.
    //
    // Inputs:
    // - vehicleId: The unique identifier of the vehicle record involved in the operation.
    // - ownerUserId: The authenticated application user ID used for ownership, authorization,
    // or audit attribution.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<VehicleOperationResult> representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<VehicleOperationResult> DeactivateAsync(
        Guid vehicleId,
        string ownerUserId,
        CancellationToken cancellationToken = default
    );
}
