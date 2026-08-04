using AutoCare.DTOs.RescheduleRequests;
using AutoCare.Models;

namespace AutoCare.Services;

// Type overview:
// Lists expected failures for customer reschedule requests.
// Callers use these values to translate expected outcomes into controlled user or API responses.
public enum CustomerBookingRescheduleFailure
{
    // No failure occurred; the operation completed successfully.
    None,
    // The required booking record could not be found.
    BookingNotFound,
    // The supplied requested appointment value does not satisfy the workflow rules.
    InvalidRequestedAppointment,
    // The current workflow state does not allow the booking be rescheduled operation.
    BookingCannotBeRescheduled,
    // Represents the expected failure condition: same appointment requested.
    SameAppointmentRequested,
    // Represents the expected failure condition: pending reschedule request exists.
    PendingRescheduleRequestExists,
    // The required reschedule request record could not be found.
    RescheduleRequestNotFound,
    // The current workflow state does not allow the reschedule request be cancelled operation.
    RescheduleRequestCannotBeCancelled
}

// Type overview:
// Represents the outcome of the customer booking reschedule workflow without using exceptions
// for expected business failures.
public sealed class CustomerBookingRescheduleResult
{
    // Contains the reschedule request value used or returned by this service-layer type.
    public BookingRescheduleRequest? RescheduleRequest { get; private init; }

    // Contains the stable business failure code when the operation did not succeed.
    public CustomerBookingRescheduleFailure Failure { get; private init; }

    // Indicates whether the operation completed successfully and a usable result value is available.
    public bool Succeeded =>
        Failure == CustomerBookingRescheduleFailure.None &&
        RescheduleRequest is not null;

    // Purpose:
    // Creates a successful operation result containing the completed workflow value and a
    // no-failure status.
    //
    // Called by:
    // Other service methods that need to construct a consistent
    // CustomerBookingRescheduleResult outcome.
    //
    // Inputs:
    // - rescheduleRequest: The request DTO containing values submitted by the controller or
    // calling workflow.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A CustomerBookingRescheduleResult representing either the successful workflow value
    // or a stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static CustomerBookingRescheduleResult Success(
        BookingRescheduleRequest rescheduleRequest
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new CustomerBookingRescheduleResult
        {
            RescheduleRequest = rescheduleRequest,
            Failure = CustomerBookingRescheduleFailure.None
        };
    }

    // Purpose:
    // Creates a failed operation result containing the supplied stable business failure code
    // and no successful value.
    //
    // Called by:
    // Other service methods that need to construct a consistent
    // CustomerBookingRescheduleResult outcome.
    //
    // Inputs:
    // - failure: The stable service-layer failure value to place in the operation result.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A CustomerBookingRescheduleResult representing either the successful workflow value
    // or a stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static CustomerBookingRescheduleResult Failed(
        CustomerBookingRescheduleFailure failure
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new CustomerBookingRescheduleResult
        {
            Failure = failure
        };
    }
}

// Type overview:
// Defines the customer booking-reschedule contract.
// Implementations should keep HTTP concerns in controllers and return stable domain results for
// expected business-rule failures.
public interface ICustomerBookingRescheduleService
{
    // Purpose:
    // Retrieves reschedule requests belonging to the authenticated customer with their
    // related booking information.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // ICustomerBookingRescheduleService contract; normally implemented by
    // CustomerBookingRescheduleService.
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
    // - An asynchronous IReadOnlyList<BookingRescheduleRequest> value used by the calling
    // controller, background task, or service.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<IReadOnlyList<BookingRescheduleRequest>> GetMyRequestsAsync(
        string customerUserId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Defines creation of a customer reschedule request after ownership, timing, and
    // duplicate-pending-request validation.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // ICustomerBookingRescheduleService contract; normally implemented by
    // CustomerBookingRescheduleService.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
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
    // - A Task<CustomerBookingRescheduleResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<CustomerBookingRescheduleResult> CreateAsync(
        Guid bookingId,
        string customerUserId,
        CreateBookingRescheduleRequest request,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Defines cancellation of a pending customer reschedule request before administrator
    // processing.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // ICustomerBookingRescheduleService contract; normally implemented by
    // CustomerBookingRescheduleService.
    //
    // Inputs:
    // - requestId: The unique identifier of the request record involved in the operation.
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
    // - A Task<CustomerBookingRescheduleResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<CustomerBookingRescheduleResult> CancelAsync(
        Guid requestId,
        string customerUserId,
        CancellationToken cancellationToken = default
    );
}
