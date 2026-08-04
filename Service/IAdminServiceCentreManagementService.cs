using AutoCare.DTOs.ServiceCentres;
using AutoCare.Models;

namespace AutoCare.Services;

// Type overview:
// Provides stable named values used to communicate application state or business failures.
// Callers use these values to translate expected outcomes into controlled user or API responses.
public enum AdminServiceCentreManagementFailure
{
    // No failure occurred; the operation completed successfully.
    None,
    // The supplied service centre details value does not satisfy the workflow rules.
    InvalidServiceCentreDetails,
    // The supplied operating hours value does not satisfy the workflow rules.
    InvalidOperatingHours,
    // The required service centre record could not be found.
    ServiceCentreNotFound,
    // A service centre with the same unique value already exists.
    ServiceCentreAlreadyExists,
    // The service centre status value was not supplied but is required for this operation.
    ServiceCentreStatusRequired,
    // Represents the expected failure condition: service centre has active bookings.
    ServiceCentreHasActiveBookings,
    // Represents the expected failure condition: service centre inactive.
    ServiceCentreInactive,
    // The required mechanic record could not be found.
    MechanicNotFound,
    // Represents the expected failure condition: mechanic already assigned.
    MechanicAlreadyAssigned,
    // The required mechanic assignment record could not be found.
    MechanicAssignmentNotFound,
    // Represents the expected failure condition: mechanic has active service centre bookings.
    MechanicHasActiveServiceCentreBookings
}

// Type overview:
// Represents the outcome of the admin service centre management workflow without using
// exceptions for expected business failures.
public sealed class AdminServiceCentreManagementOperationResult<T>
{
    // Contains the data value used or returned by this service-layer type.
    public T? Data { get; private init; }

    // Contains the stable business failure code when the operation did not succeed.
    public AdminServiceCentreManagementFailure Failure { get; private init; }

    // Indicates whether the operation completed successfully and a usable result value is available.
    public bool Succeeded =>
        Failure == AdminServiceCentreManagementFailure.None &&
        Data is not null;

    // Purpose:
    // Creates a successful operation result containing the completed workflow value and a
    // no-failure status.
    //
    // Called by:
    // Other service methods that need to construct a consistent
    // AdminServiceCentreManagementOperationResult outcome.
    //
    // Inputs:
    // - data: The data value required by this operation.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A AdminServiceCentreManagementOperationResult<T> representing either the successful
    // workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static AdminServiceCentreManagementOperationResult<T> Success(
        T data
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new AdminServiceCentreManagementOperationResult<T>
        {
            Data = data,
            Failure = AdminServiceCentreManagementFailure.None
        };
    }

    // Purpose:
    // Creates a failed operation result containing the supplied stable business failure code
    // and no successful value.
    //
    // Called by:
    // Other service methods that need to construct a consistent
    // AdminServiceCentreManagementOperationResult outcome.
    //
    // Inputs:
    // - failure: The stable service-layer failure value to place in the operation result.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A AdminServiceCentreManagementOperationResult<T> representing either the successful
    // workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static AdminServiceCentreManagementOperationResult<T> Failed(
        AdminServiceCentreManagementFailure failure
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new AdminServiceCentreManagementOperationResult<T>
        {
            Failure = failure
        };
    }
}

// Type overview:
// Carries one page of admin service centre records together with pagination metadata.
public sealed class AdminServiceCentrePage<T>
{
    // Contains the records included in the current page.
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();

    // Contains the one-based page number represented by this result.
    public int PageNumber { get; init; }

    // Contains the maximum number of records requested for this page.
    public int PageSize { get; init; }

    // Contains the total number of matching records before pagination is applied.
    public int TotalCount { get; init; }
}

// Type overview:
// Defines the administrator service-centre and mechanic-assignment contract.
// Implementations should keep HTTP concerns in controllers and return stable domain results for
// expected business-rule failures.
public interface IAdminServiceCentreManagementService
{
    // Purpose:
    // Retrieves a filtered and paginated list of service centres for administrator
    // management.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminServiceCentreManagementService contract; normally implemented by
    // AdminServiceCentreManagementService.
    //
    // Inputs:
    // - isActive: The Boolean value that controls or filters the is active state.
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
    // - An asynchronous AdminServiceCentrePage<ServiceCentre> value used by the calling
    // controller, background task, or service.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminServiceCentrePage<ServiceCentre>> GetServiceCentresAsync(
        bool? isActive,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Retrieves one service centre and its current operational details.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminServiceCentreManagementService contract; normally implemented by
    // AdminServiceCentreManagementService.
    //
    // Inputs:
    // - serviceCentreId: The unique identifier of the service centre record involved in the
    // operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - An asynchronous ServiceCentre? value used by the calling controller, background task,
    // or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<ServiceCentre?> GetServiceCentreAsync(
        Guid serviceCentreId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Validates and creates a service centre while normalizing contact information and
    // checking for duplicate centre codes.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminServiceCentreManagementService contract; normally implemented by
    // AdminServiceCentreManagementService.
    //
    // Inputs:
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
    // - A Task<AdminServiceCentreManagementOperationResult<ServiceCentre>> representing
    // either the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminServiceCentreManagementOperationResult<ServiceCentre>>
        CreateServiceCentreAsync(
            CreateServiceCentreRequest request,
            CancellationToken cancellationToken = default
        );

    // Purpose:
    // Validates and updates an existing service centre, including address, contact, capacity,
    // and operating-hour details.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminServiceCentreManagementService contract; normally implemented by
    // AdminServiceCentreManagementService.
    //
    // Inputs:
    // - serviceCentreId: The unique identifier of the service centre record involved in the
    // operation.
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
    // - A Task<AdminServiceCentreManagementOperationResult<ServiceCentre>> representing
    // either the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminServiceCentreManagementOperationResult<ServiceCentre>>
        UpdateServiceCentreAsync(
            Guid serviceCentreId,
            UpdateServiceCentreRequest request,
            CancellationToken cancellationToken = default
        );

    // Purpose:
    // Changes whether a service centre is active while protecting assignments and workflows
    // that require an operational centre.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminServiceCentreManagementService contract; normally implemented by
    // AdminServiceCentreManagementService.
    //
    // Inputs:
    // - serviceCentreId: The unique identifier of the service centre record involved in the
    // operation.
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
    // - A Task<AdminServiceCentreManagementOperationResult<ServiceCentre>> representing
    // either the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminServiceCentreManagementOperationResult<ServiceCentre>>
        UpdateServiceCentreStatusAsync(
            Guid serviceCentreId,
            UpdateServiceCentreStatusRequest request,
            CancellationToken cancellationToken = default
        );

    // Purpose:
    // Retrieves mechanics currently assigned to a service centre.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminServiceCentreManagementService contract; normally implemented by
    // AdminServiceCentreManagementService.
    //
    // Inputs:
    // - serviceCentreId: The unique identifier of the service centre record involved in the
    // operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task< AdminServiceCentreManagementOperationResult<
    // IReadOnlyList<ServiceCentreMechanicAssignment> > > representing either the successful
    // workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<
        AdminServiceCentreManagementOperationResult<
            IReadOnlyList<ServiceCentreMechanicAssignment>
        >
    > GetMechanicAssignmentsAsync(
        Guid serviceCentreId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Retrieves active mechanic accounts that are available for assignment to the selected
    // service centre.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminServiceCentreManagementService contract; normally implemented by
    // AdminServiceCentreManagementService.
    //
    // Inputs:
    // - serviceCentreId: The unique identifier of the service centre record involved in the
    // operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task< AdminServiceCentreManagementOperationResult< IReadOnlyList<ApplicationUser> >
    // > representing either the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<
        AdminServiceCentreManagementOperationResult<
            IReadOnlyList<ApplicationUser>
        >
    > GetAvailableMechanicsAsync(
        Guid serviceCentreId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Assigns an eligible mechanic to a scheduled booking after checking service-centre
    // membership and overlapping work commitments.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminServiceCentreManagementService contract; normally implemented by
    // AdminServiceCentreManagementService.
    //
    // Inputs:
    // - serviceCentreId: The unique identifier of the service centre record involved in the
    // operation.
    // - mechanicUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - assignedByAdminUserId: The application user ID used to identify the relevant assigned
    // by admin.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task< AdminServiceCentreManagementOperationResult< ServiceCentreMechanicAssignment
    // > > representing either the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<
        AdminServiceCentreManagementOperationResult<
            ServiceCentreMechanicAssignment
        >
    > AssignMechanicAsync(
        Guid serviceCentreId,
        string mechanicUserId,
        string assignedByAdminUserId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Removes a mechanic from a service centre after checking that active bookings do not
    // depend on the assignment.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminServiceCentreManagementService contract; normally implemented by
    // AdminServiceCentreManagementService.
    //
    // Inputs:
    // - serviceCentreId: The unique identifier of the service centre record involved in the
    // operation.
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
    // - A Task< AdminServiceCentreManagementOperationResult< ServiceCentreMechanicAssignment
    // > > representing either the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<
        AdminServiceCentreManagementOperationResult<
            ServiceCentreMechanicAssignment
        >
    > RemoveMechanicAsync(
        Guid serviceCentreId,
        string mechanicUserId,
        CancellationToken cancellationToken = default
    );
}
