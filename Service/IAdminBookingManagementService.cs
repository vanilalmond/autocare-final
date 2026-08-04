using AutoCare.DTOs.AdminBookings;
using AutoCare.Models;
using AutoCare.Models.Enums;

namespace AutoCare.Services;

// Type overview:
// Lists expected business-rule failures returned by administrator booking operations.
// Callers use these values to translate expected outcomes into controlled user or API responses.
public enum AdminBookingFailure
{
    // No failure occurred; the operation completed successfully.
    None,
    // The required booking record could not be found.
    BookingNotFound,
    // The supplied appointment time value does not satisfy the workflow rules.
    InvalidAppointmentTime,
    // The current workflow state does not allow the booking be confirmed operation.
    BookingCannotBeConfirmed,
    // The rejection reason value was not supplied but is required for this operation.
    RejectionReasonRequired,
    // The current workflow state does not allow the booking be rejected operation.
    BookingCannotBeRejected,
    // The current workflow state does not allow the booking be assigned operation.
    BookingCannotBeAssigned,
    // Represents the expected failure condition: booking not scheduled.
    BookingNotScheduled,
    // The booking service centre value was not supplied but is required for this operation.
    BookingServiceCentreRequired,
    // The required mechanic record could not be found.
    MechanicNotFound,
    // Represents the expected failure condition: mechanic not assigned to service centre.
    MechanicNotAssignedToServiceCentre,
    // A mechanic schedule conflict prevents the requested operation.
    MechanicScheduleConflict,
    // Represents the expected failure condition: no pending reschedule request.
    NoPendingRescheduleRequest,
    // The current workflow state does not allow the booking apply reschedule operation.
    BookingCannotApplyReschedule
}

// Type overview:
// Represents the outcome of the admin booking workflow without using exceptions for expected
// business failures.
public sealed class AdminBookingOperationResult
{
    // Contains the booking produced or changed by the operation; it is null on failure.
    public ServiceBooking? Booking { get; private init; }

    // Contains the stable business failure code when the operation did not succeed.
    public AdminBookingFailure Failure { get; private init; }

    // Indicates whether the operation completed successfully and a usable result value is available.
    public bool Succeeded =>
        Failure == AdminBookingFailure.None &&
        Booking is not null;

    // Purpose:
    // Creates a successful operation result containing the completed workflow value and a
    // no-failure status.
    //
    // Called by:
    // Other service methods that need to construct a consistent AdminBookingOperationResult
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
    // - A AdminBookingOperationResult representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static AdminBookingOperationResult Success(
        ServiceBooking booking
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new AdminBookingOperationResult
        {
            Booking = booking,
            Failure = AdminBookingFailure.None
        };
    }

    // Purpose:
    // Creates a failed operation result containing the supplied stable business failure code
    // and no successful value.
    //
    // Called by:
    // Other service methods that need to construct a consistent AdminBookingOperationResult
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
    // - A AdminBookingOperationResult representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static AdminBookingOperationResult Failed(
        AdminBookingFailure failure
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new AdminBookingOperationResult
        {
            Failure = failure
        };
    }
}

// Type overview:
// Carries one page of admin bookings records together with pagination metadata.
public sealed class AdminBookingsPage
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
// Represents the outcome of the eligible mechanics workflow without using exceptions for
// expected business failures.
public sealed class EligibleMechanicsResult
{
    // Contains mechanics eligible for or returned by the current operation.
    public IReadOnlyList<MechanicResponse> Mechanics { get; private init; }
        = Array.Empty<MechanicResponse>();

    // Contains the stable business failure code when the operation did not succeed.
    public AdminBookingFailure Failure { get; private init; }

    // Indicates whether the operation completed successfully and a usable result value is available.
    public bool Succeeded =>
        Failure == AdminBookingFailure.None;

    // Purpose:
    // Creates a successful operation result containing the completed workflow value and a
    // no-failure status.
    //
    // Called by:
    // Other service methods that need to construct a consistent EligibleMechanicsResult
    // outcome.
    //
    // Inputs:
    // - mechanics: The mechanics value required by this operation.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A EligibleMechanicsResult representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static EligibleMechanicsResult Success(
        IReadOnlyList<MechanicResponse> mechanics
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new EligibleMechanicsResult
        {
            Mechanics = mechanics,
            Failure = AdminBookingFailure.None
        };
    }

    // Purpose:
    // Creates a failed operation result containing the supplied stable business failure code
    // and no successful value.
    //
    // Called by:
    // Other service methods that need to construct a consistent EligibleMechanicsResult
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
    // - A EligibleMechanicsResult representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static EligibleMechanicsResult Failed(
        AdminBookingFailure failure
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new EligibleMechanicsResult
        {
            Failure = failure
        };
    }
}

// Type overview:
// Defines the administrator booking-management contract implemented by
// AdminBookingManagementService and consumed by controllers.
// Implementations should keep HTTP concerns in controllers and return stable domain results for
// expected business-rule failures.
public interface IAdminBookingManagementService
{
    // Purpose:
    // Retrieves a filtered and paginated administrator view of service bookings together with
    // the related customer, vehicle, service-centre, and assignment data needed by the
    // management screen.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminBookingManagementService contract; normally implemented by
    // AdminBookingManagementService.
    //
    // Inputs:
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
    // - An asynchronous AdminBookingsPage value used by the calling controller, background
    // task, or service.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminBookingsPage> GetBookingsAsync(
        BookingStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Retrieves one booking with its related details for administrator review.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminBookingManagementService contract; normally implemented by
    // AdminBookingManagementService.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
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
    Task<ServiceBooking?> GetBookingAsync(
        Guid bookingId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Retrieves active mechanic accounts, optionally limited to mechanics assigned to a
    // selected service centre.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminBookingManagementService contract; normally implemented by
    // AdminBookingManagementService.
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
    // - An asynchronous IReadOnlyList<MechanicResponse> value used by the calling controller,
    // background task, or service.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<IReadOnlyList<MechanicResponse>> GetMechanicsAsync(
        Guid? serviceCentreId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Determines which mechanics may be assigned to a booking by checking the booking state,
    // service-centre assignment, active account state, and schedule conflicts.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminBookingManagementService contract; normally implemented by
    // AdminBookingManagementService.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<EligibleMechanicsResult> representing either the successful workflow value or
    // a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<EligibleMechanicsResult> GetEligibleMechanicsAsync(
        Guid bookingId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Confirms a pending booking, applies the approved appointment and service-centre
    // details, records the administrator action, and notifies the customer.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminBookingManagementService contract; normally implemented by
    // AdminBookingManagementService.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - adminUserId: The authenticated application user ID used for ownership, authorization,
    // or audit attribution.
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
    // - A Task<AdminBookingOperationResult> representing either the successful workflow value
    // or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminBookingOperationResult> ConfirmAsync(
        Guid bookingId,
        string adminUserId,
        ConfirmBookingRequest request,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Rejects a booking that is still eligible for rejection, records the reason and workflow
    // timestamps, and notifies the customer.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminBookingManagementService contract; normally implemented by
    // AdminBookingManagementService.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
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
    // - A Task<AdminBookingOperationResult> representing either the successful workflow value
    // or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminBookingOperationResult> RejectAsync(
        Guid bookingId,
        RejectBookingRequest request,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Approves the latest pending customer reschedule request, updates the booking
    // appointment, closes the request, and notifies the customer.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminBookingManagementService contract; normally implemented by
    // AdminBookingManagementService.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - adminUserId: The authenticated application user ID used for ownership, authorization,
    // or audit attribution.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<AdminBookingOperationResult> representing either the successful workflow value
    // or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminBookingOperationResult> ApproveLatestRescheduleAsync(
        Guid bookingId,
        string adminUserId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Assigns an eligible mechanic to a scheduled booking after checking service-centre
    // membership and overlapping work commitments.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminBookingManagementService contract; normally implemented by
    // AdminBookingManagementService.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - adminUserId: The authenticated application user ID used for ownership, authorization,
    // or audit attribution.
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
    // - A Task<AdminBookingOperationResult> representing either the successful workflow value
    // or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminBookingOperationResult> AssignMechanicAsync(
        Guid bookingId,
        string adminUserId,
        AssignMechanicRequest request,
        CancellationToken cancellationToken = default
    );
}
