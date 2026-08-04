using AutoCare.Data;
using AutoCare.DTOs.Vehicles;
using AutoCare.Models;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Services;

// Type overview:
// Implements customer-owned vehicle retrieval, creation, editing, deactivation, uniqueness
// checks, and input normalization.
public class VehicleService : IVehicleService
{
    private readonly ApplicationDbContext _context;

    // Purpose:
    // Initializes VehicleService and retains the injected dependencies required to perform
    // its work. Implements customer-owned vehicle retrieval, creation, editing, deactivation,
    // uniqueness checks, and input normalization.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates VehicleService.
    //
    // Inputs:
    // - context: The Entity Framework Core database context used for AutoCare queries and
    // persistence.
    //
    // Process:
    // 1. Stores dependencies supplied by ASP.NET Core dependency injection so later
    // operations can reuse the configured database, Identity, notification, email, logging,
    // or storage components.
    //
    // Returns:
    // - A fully initialized VehicleService instance ready to execute service operations.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public VehicleService(ApplicationDbContext context)
    {
        // Step: Retain the injected context dependency so later operations can reuse the
        // configured component.
        _context = context;
    }

    // Purpose:
    // Retrieves active vehicles belonging to the specified customer account.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IVehicleService abstraction.
    //
    // Inputs:
    // - ownerUserId: The authenticated application user ID used for ownership, authorization,
    // or audit attribution.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous IReadOnlyList<Vehicle> value used by the calling controller,
    // background task, or service.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public async Task<IReadOnlyList<Vehicle>> GetActiveVehiclesAsync(
        string ownerUserId,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        return await _context.Vehicles
            .AsNoTracking()
            .Where(vehicle =>
                vehicle.OwnerUserId == ownerUserId &&
                vehicle.IsActive
            )
            .OrderByDescending(vehicle => vehicle.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    // Purpose:
    // Retrieves one active vehicle after enforcing customer ownership.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IVehicleService abstraction.
    //
    // Inputs:
    // - vehicleId: The unique identifier of the vehicle record involved in the operation.
    // - ownerUserId: The authenticated application user ID used for ownership, authorization,
    // or audit attribution.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous Vehicle? value used by the calling controller, background task, or
    // service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public async Task<Vehicle?> GetOwnedActiveVehicleAsync(
        Guid vehicleId,
        string ownerUserId,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        return await _context.Vehicles
            .AsNoTracking()
            .FirstOrDefaultAsync(vehicle =>
                vehicle.VehicleId == vehicleId &&
                vehicle.OwnerUserId == ownerUserId &&
                vehicle.IsActive,
                cancellationToken
            );
    }

    // Purpose:
    // Creates a new vehicle for a customer after normalizing identifiers and enforcing
    // registration-number and VIN uniqueness.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IVehicleService abstraction.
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
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 5. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<VehicleOperationResult> representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    public async Task<VehicleOperationResult> CreateAsync(
        string ownerUserId,
        VehicleInput input,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var registrationNumber = NormalizeRegistrationNumber(
            input.RegistrationNumber
        );

        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var vin = NormalizeVin(input.Vin);

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var registrationExists = await _context.Vehicles
            .AnyAsync(
                vehicle =>
                    vehicle.RegistrationNumber == registrationNumber,
                cancellationToken
            );

        // Step: Prevent a duplicate record or conflicting assignment before creating or
        // updating application data.
        if (registrationExists)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return VehicleOperationResult.Failed(
                VehicleOperationFailure.DuplicateRegistrationNumber
            );
        }

        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (!string.IsNullOrWhiteSpace(vin))
        {
            // Step: Query the required database records using the ownership, status, and
            // relationship filters defined by this workflow.
            var vinExists = await _context.Vehicles
                .AnyAsync(
                    vehicle => vehicle.Vin == vin,
                    cancellationToken
                );

            // Step: Prevent a duplicate record or conflicting assignment before creating or
            // updating application data.
            if (vinExists)
            {
                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return VehicleOperationResult.Failed(
                    VehicleOperationFailure.DuplicateVin
                );
            }
        }

        var now = DateTimeOffset.UtcNow;

        var vehicle = new Vehicle
        {
            OwnerUserId = ownerUserId,
            RegistrationNumber = registrationNumber,
            Vin = vin,
            Manufacturer = input.Manufacturer.Trim(),
            Model = input.Model.Trim(),
            Variant = NormalizeOptionalValue(input.Variant),
            ModelYear = input.ModelYear,
            Colour = NormalizeOptionalValue(input.Colour),
            MileageKm = input.MileageKm,
            MileageUpdatedAt = input.MileageKm.HasValue
                ? now
                : null,
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            IsActive = true,
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            CreatedAt = now,
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            UpdatedAt = now
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        };

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        _context.Vehicles.Add(vehicle);

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return VehicleOperationResult.Success(vehicle);
    }

    // Purpose:
    // Updates a customer-owned active vehicle after enforcing ownership and excluding the
    // current record from registration-number and VIN uniqueness checks.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IVehicleService abstraction.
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
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 5. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<VehicleOperationResult> representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    public async Task<VehicleOperationResult> UpdateAsync(
        Guid vehicleId,
        string ownerUserId,
        VehicleInput input,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var vehicle = await _context.Vehicles
            .FirstOrDefaultAsync(existingVehicle =>
                existingVehicle.VehicleId == vehicleId &&
                existingVehicle.OwnerUserId == ownerUserId &&
                existingVehicle.IsActive,
                cancellationToken
            );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (vehicle is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return VehicleOperationResult.Failed(
                VehicleOperationFailure.VehicleNotFound
            );
        }

        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var registrationNumber = NormalizeRegistrationNumber(
            input.RegistrationNumber
        );

        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var vin = NormalizeVin(input.Vin);

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var registrationExists = await _context.Vehicles
            .AnyAsync(existingVehicle =>
                existingVehicle.VehicleId != vehicleId &&
                existingVehicle.RegistrationNumber == registrationNumber,
                cancellationToken
            );

        // Step: Prevent a duplicate record or conflicting assignment before creating or
        // updating application data.
        if (registrationExists)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return VehicleOperationResult.Failed(
                VehicleOperationFailure.DuplicateRegistrationNumber
            );
        }

        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (!string.IsNullOrWhiteSpace(vin))
        {
            // Step: Query the required database records using the ownership, status, and
            // relationship filters defined by this workflow.
            var vinExists = await _context.Vehicles
                .AnyAsync(existingVehicle =>
                    existingVehicle.VehicleId != vehicleId &&
                    existingVehicle.Vin == vin,
                cancellationToken
            );

            // Step: Prevent a duplicate record or conflicting assignment before creating or
            // updating application data.
            if (vinExists)
            {
                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return VehicleOperationResult.Failed(
                    VehicleOperationFailure.DuplicateVin
                );
            }
        }

        var now = DateTimeOffset.UtcNow;

        if (vehicle.MileageKm != input.MileageKm)
        {
            vehicle.MileageUpdatedAt = now;
        }

        vehicle.RegistrationNumber = registrationNumber;
        vehicle.Vin = vin;
        vehicle.Manufacturer = input.Manufacturer.Trim();
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        vehicle.Model = input.Model.Trim();
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        vehicle.Variant = NormalizeOptionalValue(input.Variant);
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        vehicle.ModelYear = input.ModelYear;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        vehicle.Colour = NormalizeOptionalValue(input.Colour);
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        vehicle.MileageKm = input.MileageKm;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        vehicle.UpdatedAt = now;

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return VehicleOperationResult.Success(vehicle);
    }

    // Purpose:
    // Soft-deactivates a customer-owned active vehicle so historical bookings remain valid
    // while the vehicle is no longer available for new work.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IVehicleService abstraction.
    //
    // Inputs:
    // - vehicleId: The unique identifier of the vehicle record involved in the operation.
    // - ownerUserId: The authenticated application user ID used for ownership, authorization,
    // or audit attribution.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 4. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<VehicleOperationResult> representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    public async Task<VehicleOperationResult> DeactivateAsync(
        Guid vehicleId,
        string ownerUserId,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var vehicle = await _context.Vehicles
            .FirstOrDefaultAsync(existingVehicle =>
                existingVehicle.VehicleId == vehicleId &&
                existingVehicle.OwnerUserId == ownerUserId &&
                existingVehicle.IsActive,
                cancellationToken
            );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (vehicle is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return VehicleOperationResult.Failed(
                // Step: Persist the validated entity changes through the current Entity
                // Framework unit of work.
                VehicleOperationFailure.VehicleNotFound
            );
        }

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        vehicle.IsActive = false;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        vehicle.UpdatedAt = DateTimeOffset.UtcNow;

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return VehicleOperationResult.Success(vehicle);
    }

    // Purpose:
    // Trims and uppercases a vehicle registration number for consistent uniqueness checks and
    // storage.
    //
    // Called by:
    // Other methods inside VehicleService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - value: The successful value to store in the operation result.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A string used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private static string NormalizeRegistrationNumber(string value)
    {
        return value.Trim().ToUpperInvariant();
    }

    // Purpose:
    // Normalizes an optional vehicle identification number and uppercases it for consistent
    // uniqueness checks.
    //
    // Called by:
    // Other methods inside VehicleService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - value: The successful value to store in the operation result.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A string? used by the calling workflow.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private static string? NormalizeVin(string? value)
    {
        return NormalizeOptionalValue(value)?.ToUpperInvariant();
    }

    // Purpose:
    // Trims optional text and converts empty input to null so storage and comparisons remain
    // consistent.
    //
    // Called by:
    // Other methods inside VehicleService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - value: The successful value to store in the operation result.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A string? used by the calling workflow.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    private static string? NormalizeOptionalValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}
