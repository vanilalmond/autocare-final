using AutoCare.DTOs.Bookings;
using AutoCare.Models;

namespace AutoCare.Services;

// Type overview:
// Lists expected failures for customer booking operations.
// Callers use these values to translate expected outcomes into controlled user or API responses.
public enum CustomerBookingFailure
{
    // No failure occurred; the operation completed successfully.
    None,
    // The required booking record could not be found.
    BookingNotFound,
    // The required vehicle record could not be found.
    VehicleNotFound,
    // The service centre value was not supplied but is required for this operation.
    ServiceCentreRequired,
    // The supplied service centre value does not satisfy the workflow rules.
    InvalidServiceCentre,
    // Represents the expected failure condition: no service selected.
    NoServiceSelected,
    // A duplicate service selection prevents creation or update.
    DuplicateServiceSelection,
    // The supplied service selection value does not satisfy the workflow rules.
    InvalidServiceSelection,
    // The supplied appointment time value does not satisfy the workflow rules.
    InvalidAppointmentTime,
    // The supplied cancellation reason value does not satisfy the workflow rules.
    InvalidCancellationReason,
    // The current workflow state does not allow the booking be cancelled operation.
    BookingCannotBeCancelled
}

// Type overview:
// Represents the outcome of the customer booking workflow without using exceptions for
// expected business failures.
public sealed class CustomerBookingResult
{
    // Contains the booking produced or changed by the operation; it is null on failure.
    public ServiceBooking? Booking { get; private init; }

    // Contains the stable business failure code when the operation did not succeed.
    public CustomerBookingFailure Failure { get; private init; }

    // Indicates whether the operation completed successfully and a usable result value is available.
    public bool Succeeded =>
        Failure == CustomerBookingFailure.None &&
        Booking is not null;

    // Purpose:
    // Creates a successful operation result containing the completed workflow value and a
    // no-failure status.
    //
    // Called by:
    // Other service methods that need to construct a consistent CustomerBookingResult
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
    // - A CustomerBookingResult representing either the successful workflow value or a stable
    // expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static CustomerBookingResult Success(ServiceBooking booking)
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new CustomerBookingResult
        {
            Booking = booking,
            Failure = CustomerBookingFailure.None
        };
    }

    // Purpose:
    // Creates a failed operation result containing the supplied stable business failure code
    // and no successful value.
    //
    // Called by:
    // Other service methods that need to construct a consistent CustomerBookingResult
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
    // - A CustomerBookingResult representing either the successful workflow value or a stable
    // expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static CustomerBookingResult Failed(
        CustomerBookingFailure failure
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new CustomerBookingResult
        {
            Failure = failure
        };
    }
}

// Type overview:
// Groups application data or behavior used by the AutoCare service layer.
public sealed class CustomerBookingCreationData
{
    // Contains the vehicles collection returned by the service.
    public IReadOnlyList<Vehicle> Vehicles { get; init; }
        = Array.Empty<Vehicle>();

    // Contains the service centres collection returned by the service.
    public IReadOnlyList<ServiceCentre> ServiceCentres { get; init; }
        = Array.Empty<ServiceCentre>();

    // Contains the service types collection returned by the service.
    public IReadOnlyList<ServiceType> ServiceTypes { get; init; }
        = Array.Empty<ServiceType>();
}

// Type overview:
// Defines the customer booking-management contract.
// Implementations should keep HTTP concerns in controllers and return stable domain results for
// expected business-rule failures.
public interface ICustomerBookingService
{
    // Purpose:
    // Retrieves bookings belonging to the authenticated customer with the related details
    // required by booking history screens.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // ICustomerBookingService contract; normally implemented by CustomerBookingService.
    //
    // Inputs:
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
    // - An asynchronous IReadOnlyList<ServiceBooking> value used by the calling controller,
    // background task, or service.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<IReadOnlyList<ServiceBooking>> GetMyBookingsAsync(
        string customerUserId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Retrieves one booking after enforcing customer ownership.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // ICustomerBookingService contract; normally implemented by CustomerBookingService.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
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
    // - An asynchronous ServiceBooking? value used by the calling controller, background
    // task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<ServiceBooking?> GetMyBookingAsync(
        Guid bookingId,
        string customerUserId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Loads the active vehicles, service types, and service centres required to display and
    // validate the booking-creation form.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // ICustomerBookingService contract; normally implemented by CustomerBookingService.
    //
    // Inputs:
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
    // - An asynchronous CustomerBookingCreationData value used by the calling controller,
    // background task, or service.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<CustomerBookingCreationData> GetCreationDataAsync(
        string customerUserId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Defines creation of a customer booking after vehicle, service, centre, appointment, and
    // ownership validation.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // ICustomerBookingService contract; normally implemented by CustomerBookingService.
    //
    // Inputs:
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
    // - A Task<CustomerBookingResult> representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<CustomerBookingResult> CreateAsync(
        string customerUserId,
        CreateBookingRequest request,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Defines cancellation of a customer-owned booking when its current status permits
    // cancellation.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // ICustomerBookingService contract; normally implemented by CustomerBookingService.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - customerUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - cancellationReason: The cancellation reason value required by this operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<CustomerBookingResult> representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<CustomerBookingResult> CancelAsync(
        Guid bookingId,
        string customerUserId,
        string cancellationReason,
        CancellationToken cancellationToken = default
    );
}
