using AutoCare.Common.Constants;
using AutoCare.Data;
using AutoCare.DTOs.RescheduleRequests;
using AutoCare.Models;
using AutoCare.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using AutoCare.Common.Time;

namespace AutoCare.Services;

// Type overview:
// Implements customer reschedule-request retrieval, creation, and cancellation while
// enforcing booking ownership and status rules.
public class CustomerBookingRescheduleService
    : ICustomerBookingRescheduleService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly INotificationService _notificationService;

    // Purpose:
    // Initializes CustomerBookingRescheduleService and retains the injected dependencies
    // required to perform its work. Implements customer reschedule-request retrieval,
    // creation, and cancellation while enforcing booking ownership and status rules.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates CustomerBookingRescheduleService.
    //
    // Inputs:
    // - context: The Entity Framework Core database context used for AutoCare queries and
    // persistence.
    // - userManager: The Identity user whose account or response data is being processed.
    // - notificationService: An injected application abstraction responsible for the related
    // workflow or external integration.
    //
    // Process:
    // 1. Stores dependencies supplied by ASP.NET Core dependency injection so later
    // operations can reuse the configured database, Identity, notification, email, logging,
    // or storage components.
    // 2. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    // 3. Queues user notifications describing the resulting workflow change within the same
    // unit of work.
    //
    // Returns:
    // - A fully initialized CustomerBookingRescheduleService instance ready to execute
    // service operations.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public CustomerBookingRescheduleService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        INotificationService notificationService
    )
    {
        // Step: Retain the injected context dependency so later operations can reuse the
        // configured component.
        _context = context;
        // Step: Retain the injected user manager dependency so later operations can reuse the
        // configured component.
        _userManager = userManager;
        // Step: Retain the injected notification service dependency so later operations can
        // reuse the configured component.
        _notificationService = notificationService;
    }

    // Purpose:
    // Retrieves reschedule requests belonging to the authenticated customer with their
    // related booking information.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the ICustomerBookingRescheduleService abstraction.
    //
    // Inputs:
    // - customerUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous IReadOnlyList<BookingRescheduleRequest> value used by the calling
    // controller, background task, or service.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public async Task<IReadOnlyList<BookingRescheduleRequest>>
        GetMyRequestsAsync(
            string customerUserId,
            CancellationToken cancellationToken = default
        )
    {
        return await RequestDetailsQuery()
            .Where(request =>
                request.RequestedByCustomerUserId == customerUserId
            )
            .OrderByDescending(request => request.UpdatedAt)
            .ThenByDescending(request => request.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    // Purpose:
    // Creates a reschedule request for a customer-owned booking after validating the proposed
    // appointment and preventing duplicate pending requests.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the ICustomerBookingRescheduleService abstraction.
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
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    // 3. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 4. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 5. Queues user notifications describing the resulting workflow change within the same
    // unit of work.
    // 6. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 7. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<CustomerBookingRescheduleResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    public async Task<CustomerBookingRescheduleResult> CreateAsync(
        Guid bookingId,
        string customerUserId,
        CreateBookingRescheduleRequest request,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Validate the relevant appointment, expiry, resend, or scheduling window
        // before continuing.
        if (request.RequestedAppointmentAt <= DateTimeOffset.UtcNow)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return CustomerBookingRescheduleResult.Failed(
                CustomerBookingRescheduleFailure
                    .InvalidRequestedAppointment
            );
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var booking = await _context.ServiceBookings
            .FirstOrDefaultAsync(existingBooking =>
                existingBooking.BookingId == bookingId &&
                existingBooking.CustomerUserId == customerUserId,
                cancellationToken
            );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (booking is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return CustomerBookingRescheduleResult.Failed(
                CustomerBookingRescheduleFailure.BookingNotFound
            );
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (booking.Status is not BookingStatus.Pending
            and not BookingStatus.Confirmed)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return CustomerBookingRescheduleResult.Failed(
                CustomerBookingRescheduleFailure
                    .BookingCannotBeRescheduled
            );
        }

        var currentAppointmentAt =
            booking.ScheduledAppointmentAt ??
            booking.RequestedAppointmentAt;

        // Step: Validate the relevant appointment, expiry, resend, or scheduling window
        // before continuing.
        if (request.RequestedAppointmentAt == currentAppointmentAt)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return CustomerBookingRescheduleResult.Failed(
                CustomerBookingRescheduleFailure
                    .SameAppointmentRequested
            );
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var pendingRequests = await _context.BookingRescheduleRequests
            .Where(existingRequest =>
                existingRequest.BookingId == bookingId &&
                existingRequest.Status ==
                    BookingRescheduleRequestStatus.Pending
            )
            .OrderByDescending(existingRequest =>
                existingRequest.UpdatedAt
            )
            .ThenByDescending(existingRequest =>
                existingRequest.CreatedAt
            )
            .ToListAsync(cancellationToken);

        var latestPendingRequest = pendingRequests.FirstOrDefault();

        // Step: Validate the relevant appointment, expiry, resend, or scheduling window
        // before continuing.
        if (latestPendingRequest is not null &&
            latestPendingRequest.RequestedAppointmentAt ==
                request.RequestedAppointmentAt)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return CustomerBookingRescheduleResult.Failed(
                CustomerBookingRescheduleFailure
                    .SameAppointmentRequested
            );
        }

        var now = DateTimeOffset.UtcNow;

        foreach (var pendingRequest in pendingRequests)
        {
            // Step: Apply the validated workflow-state change and record the corresponding
            // lifecycle information.
            pendingRequest.Status =
                BookingRescheduleRequestStatus.Cancelled;
            // Step: Apply the validated workflow-state change and record the corresponding
            // lifecycle information.
            pendingRequest.CancelledAt = now;
            pendingRequest.UpdatedAt = now;
        }

        var rescheduleRequest = new BookingRescheduleRequest
        {
            BookingId = bookingId,
            RequestedByCustomerUserId = customerUserId,
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            RequestedAppointmentAt = request.RequestedAppointmentAt,
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            CustomerReason = NormalizeOptionalValue(
                // Step: Add the new entity to Entity Framework change tracking so it will be
                // inserted during the next save.
                request.CustomerReason
            ),
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            Status = BookingRescheduleRequestStatus.Pending
        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        };

        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        _context.BookingRescheduleRequests.Add(rescheduleRequest);

        var admins = await _userManager.GetUsersInRoleAsync(
            AppRoles.Admin
        );

        // Step: Queue a user notification in the current unit of work so it is committed with
        // the related business change.
        var notificationAction = latestPendingRequest is null
            ? "has a new reschedule request"
            : "has an updated reschedule request";

        // Step: Queue a user notification in the current unit of work so it is committed with
        // the related business change.
        foreach (var admin in admins.Where(admin => admin.IsActive))
        {
            // Step: Queue a user notification in the current unit of work so it is committed
            // with the related business change.
            _notificationService.Queue(
                admin.Id,
                NotificationType.RescheduleRequestSubmitted,
                "Booking reschedule request",
                // Step: Persist the validated entity changes through the current Entity
                // Framework unit of work.
                $"Booking {booking.BookingReference} {notificationAction} " +
                // Step: Persist the validated entity changes through the current Entity
                // Framework unit of work.
                $"for {rescheduleRequest.RequestedAppointmentAt.ToAutoCareTime():ddd, dd MMM yyyy HH:mm zzz}.",
                // Step: Persist the validated entity changes through the current Entity
                // Framework unit of work.
                NotificationRelatedEntityType.RescheduleRequest,
                // Step: Persist the validated entity changes through the current Entity
                // Framework unit of work.
                rescheduleRequest.BookingRescheduleRequestId
            );
        }

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        var createdRequest = await RequestDetailsQuery()
            .FirstAsync(existingRequest =>
                existingRequest.BookingRescheduleRequestId ==
                    rescheduleRequest.BookingRescheduleRequestId,
                cancellationToken
            );

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return CustomerBookingRescheduleResult.Success(
            createdRequest
        );
    }

    // Purpose:
    // Cancels a pending reschedule request after enforcing customer ownership and confirming
    // that the request has not already been processed.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the ICustomerBookingRescheduleService abstraction.
    //
    // Inputs:
    // - requestId: The unique identifier of the request record involved in the operation.
    // - customerUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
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
    // - A Task<CustomerBookingRescheduleResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    public async Task<CustomerBookingRescheduleResult> CancelAsync(
        Guid requestId,
        string customerUserId,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var rescheduleRequest = await _context.BookingRescheduleRequests
            .FirstOrDefaultAsync(existingRequest =>
                existingRequest.BookingRescheduleRequestId == requestId &&
                existingRequest.RequestedByCustomerUserId == customerUserId,
                cancellationToken
            );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (rescheduleRequest is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return CustomerBookingRescheduleResult.Failed(
                CustomerBookingRescheduleFailure
                    .RescheduleRequestNotFound
            );
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (rescheduleRequest.Status !=
            BookingRescheduleRequestStatus.Pending)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return CustomerBookingRescheduleResult.Failed(
                CustomerBookingRescheduleFailure
                    .RescheduleRequestCannotBeCancelled
            );
        }

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        rescheduleRequest.Status =
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            BookingRescheduleRequestStatus.Cancelled;

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        rescheduleRequest.CancelledAt = DateTimeOffset.UtcNow;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        rescheduleRequest.UpdatedAt = DateTimeOffset.UtcNow;

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        var updatedRequest = await RequestDetailsQuery()
            .FirstAsync(existingRequest =>
                existingRequest.BookingRescheduleRequestId == requestId,
                cancellationToken
            );

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return CustomerBookingRescheduleResult.Success(
            updatedRequest
        );
    }

    // Purpose:
    // Builds the reusable query that loads reschedule requests and their related booking
    // details.
    //
    // Called by:
    // Other methods inside CustomerBookingRescheduleService; this helper is not exposed
    // directly to controllers.
    //
    // Inputs:
    // - None; required context comes from injected dependencies or the current service state.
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
    // - A IQueryable<BookingRescheduleRequest> used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private IQueryable<BookingRescheduleRequest> RequestDetailsQuery()
    {
        return _context.BookingRescheduleRequests
            .AsNoTracking()
            .Include(request => request.Booking)
                .ThenInclude(booking => booking.Vehicle)
            .Include(request => request.Booking)
                .ThenInclude(booking => booking.CustomerUser)
            .Include(request => request.RequestedByCustomerUser)
            .Include(request => request.DecidedByAdminUser);
    }

    // Purpose:
    // Trims optional text and converts empty input to null so storage and comparisons remain
    // consistent.
    //
    // Called by:
    // Other methods inside CustomerBookingRescheduleService; this helper is not exposed
    // directly to controllers.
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
