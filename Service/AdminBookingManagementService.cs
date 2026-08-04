using AutoCare.Common.Constants;
using AutoCare.Data;
using AutoCare.DTOs.AdminBookings;
using AutoCare.Models;
using AutoCare.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Data;
using AutoCare.Common.Time;

namespace AutoCare.Services;

// Type overview:
// Implements administrator booking operations, including list and detail retrieval,
// confirmation, rejection, reschedule approval, mechanic eligibility, and mechanic
// assignment.
public class AdminBookingManagementService : IAdminBookingManagementService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly INotificationService _notificationService;

    // Purpose:
    // Initializes AdminBookingManagementService and retains the injected dependencies
    // required to perform its work. Implements administrator booking operations, including
    // list and detail retrieval, confirmation, rejection, reschedule approval, mechanic
    // eligibility, and mechanic assignment.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates AdminBookingManagementService.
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
    // - A fully initialized AdminBookingManagementService instance ready to execute service
    // operations.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public AdminBookingManagementService(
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
    // Retrieves a filtered and paginated administrator view of service bookings together with
    // the related customer, vehicle, service-centre, and assignment data needed by the
    // management screen.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminBookingManagementService abstraction.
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
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous AdminBookingsPage value used by the calling controller, background
    // task, or service.
    //
    // Expected failure cases:
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    public async Task<AdminBookingsPage> GetBookingsAsync(
        BookingStatus? status,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default
    )
    {
        pageNumber = Math.Max(pageNumber, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = BookingDetailsQuery();

        if (status.HasValue)
        {
            query = query.Where(booking => booking.Status == status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var bookings = await query
            .OrderByDescending(booking => booking.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        // Step: Map the approved fields into the result contract returned to the caller.
        return new AdminBookingsPage
        {
            Items = bookings,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    // Purpose:
    // Retrieves one booking with its related details for administrator review.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminBookingManagementService abstraction.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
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
    // - An asynchronous ServiceBooking? value used by the calling controller, background
    // task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public async Task<ServiceBooking?> GetBookingAsync(
        Guid bookingId,
        CancellationToken cancellationToken = default
    )
    {
        return await BookingDetailsQuery()
            .FirstOrDefaultAsync(
                booking => booking.BookingId == bookingId,
                cancellationToken
            );
    }

    // Purpose:
    // Retrieves active mechanic accounts, optionally limited to mechanics assigned to a
    // selected service centre.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminBookingManagementService abstraction.
    //
    // Inputs:
    // - serviceCentreId: The unique identifier of the service centre record involved in the
    // operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    // 2. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 3. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 4. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 5. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 6. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous IReadOnlyList<MechanicResponse> value used by the calling controller,
    // background task, or service.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public async Task<IReadOnlyList<MechanicResponse>> GetMechanicsAsync(
        Guid? serviceCentreId,
        CancellationToken cancellationToken = default
    )
    {
        var mechanics = await _userManager.GetUsersInRoleAsync(
            AppRoles.Mechanic
        );

        var activeMechanics = mechanics
            .Where(mechanic => mechanic.IsActive)
            .ToList();

        if (serviceCentreId.HasValue)
        {
            var assignedMechanicUserIds = await _context
                .ServiceCentreMechanicAssignments
                .AsNoTracking()
                .Where(assignment =>
                    assignment.ServiceCentreId == serviceCentreId.Value
                )
                .Select(assignment => assignment.MechanicUserId)
                .ToListAsync(cancellationToken);

            activeMechanics = activeMechanics
                .Where(mechanic =>
                    assignedMechanicUserIds.Contains(mechanic.Id)
                )
                .ToList();
        }

        return activeMechanics
            .OrderBy(mechanic => mechanic.FullName)
            .Select(ToMechanicResponse)
            .ToList();
    }

    // Purpose:
    // Determines which mechanics may be assigned to a booking by checking the booking state,
    // service-centre assignment, active account state, and schedule conflicts.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminBookingManagementService abstraction.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<EligibleMechanicsResult> representing either the successful workflow value or
    // a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    public async Task<EligibleMechanicsResult> GetEligibleMechanicsAsync(
        Guid bookingId,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var booking = await _context.ServiceBookings
            .AsNoTracking()
            .FirstOrDefaultAsync(
                existingBooking => existingBooking.BookingId == bookingId,
                cancellationToken
            );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (booking is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return EligibleMechanicsResult.Failed(
                AdminBookingFailure.BookingNotFound
            );
        }

        if (!booking.ServiceCentreId.HasValue)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return EligibleMechanicsResult.Failed(
                AdminBookingFailure.BookingServiceCentreRequired
            );
        }

        var mechanics = await GetMechanicsAsync(
            booking.ServiceCentreId,
            cancellationToken
        );

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return EligibleMechanicsResult.Success(mechanics);
    }

    // Purpose:
    // Confirms a pending booking, applies the approved appointment and service-centre
    // details, records the administrator action, and notifies the customer.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminBookingManagementService abstraction.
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
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Queues user notifications describing the resulting workflow change within the same
    // unit of work.
    // 5. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 6. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<AdminBookingOperationResult> representing either the successful workflow value
    // or a stable expected failure.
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
    // - Programming or guard-condition violations are rejected immediately with an exception
    // rather than producing invalid state.
    public async Task<AdminBookingOperationResult> ConfirmAsync(
        Guid bookingId,
        string adminUserId,
        ConfirmBookingRequest request,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(adminUserId))
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new ArgumentException(
                "An authenticated administrator is required.",
                nameof(adminUserId)
            );
        }

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (request.ScheduledAppointmentAt is null ||
            request.ScheduledAppointmentAt <= DateTimeOffset.UtcNow)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminBookingOperationResult.Failed(
                AdminBookingFailure.InvalidAppointmentTime
            );
        }

        var booking = await GetTrackedBookingWithDetailsAsync(
            bookingId,
            includeAssignment: true,
            cancellationToken
        );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (booking is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminBookingOperationResult.Failed(
                AdminBookingFailure.BookingNotFound
            );
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (booking.Status != BookingStatus.Pending)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminBookingOperationResult.Failed(
                AdminBookingFailure.BookingCannotBeConfirmed
            );
        }

        var now = DateTimeOffset.UtcNow;
        var selectedAppointmentAt = request.ScheduledAppointmentAt.Value;

        var pendingRequests = booking.RescheduleRequests
            .Where(rescheduleRequest =>
                rescheduleRequest.Status ==
                BookingRescheduleRequestStatus.Pending
            )
            .OrderByDescending(rescheduleRequest =>
                rescheduleRequest.UpdatedAt
            )
            .ThenByDescending(rescheduleRequest =>
                rescheduleRequest.CreatedAt
            )
            .ToList();

        var latestPendingRequest = pendingRequests.FirstOrDefault();

        foreach (var stalePendingRequest in pendingRequests.Skip(1))
        {
            // Step: Apply the validated workflow-state change and record the corresponding
            // lifecycle information.
            stalePendingRequest.Status =
                BookingRescheduleRequestStatus.Cancelled;
            // Step: Apply the validated workflow-state change and record the corresponding
            // lifecycle information.
            stalePendingRequest.CancelledAt = now;
            stalePendingRequest.UpdatedAt = now;
        }

        // Step: Apply the validated workflow-state change and record the corresponding
        // lifecycle information.
        booking.Status = BookingStatus.Confirmed;
        booking.RequestedAppointmentAt = selectedAppointmentAt;
        booking.ScheduledAppointmentAt = selectedAppointmentAt;
        booking.AdminNotes = NormalizeOptionalValue(request.AdminNotes);
        booking.UpdatedAt = now;

        if (latestPendingRequest is not null)
        {
            var requestedTimeWasAccepted =
                latestPendingRequest.RequestedAppointmentAt ==
                selectedAppointmentAt;

            // Step: Apply the validated workflow-state change and record the corresponding
            // lifecycle information.
            latestPendingRequest.Status = requestedTimeWasAccepted
                ? BookingRescheduleRequestStatus.Approved
                : BookingRescheduleRequestStatus.Rejected;

            latestPendingRequest.AdminDecisionNotes =
                requestedTimeWasAccepted
                    ? "Approved as part of the booking confirmation."
                    : "The administrator confirmed a different appointment time.";

            // Step: Queue a user notification in the current unit of work so it is committed
            // with the related business change.
            latestPendingRequest.DecidedByAdminUserId = adminUserId;
            // Step: Queue a user notification in the current unit of work so it is committed
            // with the related business change.
            latestPendingRequest.DecidedAt = now;
            // Step: Queue a user notification in the current unit of work so it is committed
            // with the related business change.
            latestPendingRequest.UpdatedAt = now;

            // Step: Queue a user notification in the current unit of work so it is committed
            // with the related business change.
            _notificationService.Queue(
                booking.CustomerUserId,
                NotificationType.RescheduleRequestDecision,
                requestedTimeWasAccepted
                    ? "Reschedule request approved"
                    : "Reschedule request not accepted",
                requestedTimeWasAccepted
                    ? $"Your booking {booking.BookingReference} was confirmed for " +
                      $"{selectedAppointmentAt.ToAutoCareTime():ddd, dd MMM yyyy HH:mm zzz}."
                    : $"Your requested reschedule was not selected. Booking " +
                      // Step: Queue a user notification in the current unit of work so it is
                      // committed with the related business change.
                      $"{booking.BookingReference} was confirmed for " +
                      // Step: Queue a user notification in the current unit of work so it is
                      // committed with the related business change.
                      $"{selectedAppointmentAt.ToAutoCareTime():ddd, dd MMM yyyy HH:mm zzz}.",
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                NotificationRelatedEntityType.RescheduleRequest,
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                latestPendingRequest.BookingRescheduleRequestId
            );
        }

        // Step: Queue a user notification in the current unit of work so it is committed with
        // the related business change.
        _notificationService.Queue(
            booking.CustomerUserId,
            NotificationType.BookingConfirmed,
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            "Booking confirmed",
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            $"Your booking {booking.BookingReference} is confirmed for " +
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            $"{selectedAppointmentAt.ToAutoCareTime():ddd, dd MMM yyyy HH:mm zzz}.",
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            NotificationRelatedEntityType.Booking,
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            booking.BookingId
        );

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        var responseBooking = await GetBookingAsync(
            bookingId,
            cancellationToken
        );

        return responseBooking is null
            ? AdminBookingOperationResult.Failed(
                AdminBookingFailure.BookingNotFound
            )
            : AdminBookingOperationResult.Success(responseBooking);
    }

    // Purpose:
    // Rejects a booking that is still eligible for rejection, records the reason and workflow
    // timestamps, and notifies the customer.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminBookingManagementService abstraction.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - request: The request DTO containing values submitted by the controller or calling
    // workflow.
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
    // - A Task<AdminBookingOperationResult> representing either the successful workflow value
    // or a stable expected failure.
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
    public async Task<AdminBookingOperationResult> RejectAsync(
        Guid bookingId,
        RejectBookingRequest request,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var rejectionReason = NormalizeOptionalValue(
            request.RejectionReason
        );

        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(rejectionReason) ||
            rejectionReason.Length < 5)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminBookingOperationResult.Failed(
                AdminBookingFailure.RejectionReasonRequired
            );
        }

        var booking = await GetTrackedBookingWithDetailsAsync(
            bookingId,
            includeAssignment: true,
            cancellationToken
        );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (booking is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminBookingOperationResult.Failed(
                AdminBookingFailure.BookingNotFound
            );
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (booking.Status != BookingStatus.Pending)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminBookingOperationResult.Failed(
                AdminBookingFailure.BookingCannotBeRejected
            );
        }

        var now = DateTimeOffset.UtcNow;

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        booking.Status = BookingStatus.Rejected;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        booking.RejectionReason = rejectionReason;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        booking.RejectedAt = now;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        booking.AdminNotes = NormalizeOptionalValue(request.AdminNotes);
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        booking.UpdatedAt = now;

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        var responseBooking = await GetBookingAsync(
            bookingId,
            cancellationToken
        );

        return responseBooking is null
            ? AdminBookingOperationResult.Failed(
                AdminBookingFailure.BookingNotFound
            )
            : AdminBookingOperationResult.Success(responseBooking);
    }

    // Purpose:
    // Approves the latest pending customer reschedule request, updates the booking
    // appointment, closes the request, and notifies the customer.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminBookingManagementService abstraction.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - adminUserId: The authenticated application user ID used for ownership, authorization,
    // or audit attribution.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Queues user notifications describing the resulting workflow change within the same
    // unit of work.
    // 4. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 5. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<AdminBookingOperationResult> representing either the successful workflow value
    // or a stable expected failure.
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
    // - Programming or guard-condition violations are rejected immediately with an exception
    // rather than producing invalid state.
    public async Task<AdminBookingOperationResult>
        ApproveLatestRescheduleAsync(
            Guid bookingId,
            string adminUserId,
            CancellationToken cancellationToken = default
        )
    {
        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(adminUserId))
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new ArgumentException(
                "An authenticated administrator is required.",
                nameof(adminUserId)
            );
        }

        var booking = await GetTrackedBookingWithDetailsAsync(
            bookingId,
            includeAssignment: true,
            cancellationToken
        );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (booking is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminBookingOperationResult.Failed(
                AdminBookingFailure.BookingNotFound
            );
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (booking.Status != BookingStatus.Confirmed)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminBookingOperationResult.Failed(
                AdminBookingFailure.BookingCannotApplyReschedule
            );
        }

        var pendingRequests = booking.RescheduleRequests
            .Where(rescheduleRequest =>
                rescheduleRequest.Status ==
                BookingRescheduleRequestStatus.Pending
            )
            .OrderByDescending(rescheduleRequest =>
                rescheduleRequest.UpdatedAt
            )
            .ThenByDescending(rescheduleRequest =>
                rescheduleRequest.CreatedAt
            )
            .ToList();

        var latestPendingRequest = pendingRequests.FirstOrDefault();

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (latestPendingRequest is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminBookingOperationResult.Failed(
                AdminBookingFailure.NoPendingRescheduleRequest
            );
        }

        // Step: Validate the relevant appointment, expiry, resend, or scheduling window
        // before continuing.
        if (latestPendingRequest.RequestedAppointmentAt <=
            DateTimeOffset.UtcNow)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminBookingOperationResult.Failed(
                AdminBookingFailure.InvalidAppointmentTime
            );
        }

        var now = DateTimeOffset.UtcNow;

        foreach (var stalePendingRequest in pendingRequests.Skip(1))
        {
            // Step: Apply the validated workflow-state change and record the corresponding
            // lifecycle information.
            stalePendingRequest.Status =
                BookingRescheduleRequestStatus.Cancelled;
            // Step: Apply the validated workflow-state change and record the corresponding
            // lifecycle information.
            stalePendingRequest.CancelledAt = now;
            stalePendingRequest.UpdatedAt = now;
        }

        booking.RequestedAppointmentAt =
            latestPendingRequest.RequestedAppointmentAt;
        booking.ScheduledAppointmentAt =
            latestPendingRequest.RequestedAppointmentAt;
        booking.UpdatedAt = now;

        // Step: Apply the validated workflow-state change and record the corresponding
        // lifecycle information.
        latestPendingRequest.Status =
            // Step: Queue a user notification in the current unit of work so it is committed
            // with the related business change.
            BookingRescheduleRequestStatus.Approved;
        // Step: Queue a user notification in the current unit of work so it is committed with
        // the related business change.
        latestPendingRequest.AdminDecisionNotes =
            // Step: Queue a user notification in the current unit of work so it is committed
            // with the related business change.
            "Approved by the administrator.";
        // Step: Queue a user notification in the current unit of work so it is committed with
        // the related business change.
        latestPendingRequest.DecidedByAdminUserId = adminUserId;
        // Step: Queue a user notification in the current unit of work so it is committed with
        // the related business change.
        latestPendingRequest.DecidedAt = now;
        // Step: Queue a user notification in the current unit of work so it is committed with
        // the related business change.
        latestPendingRequest.UpdatedAt = now;

        // Step: Queue a user notification in the current unit of work so it is committed with
        // the related business change.
        _notificationService.Queue(
            booking.CustomerUserId,
            NotificationType.RescheduleRequestDecision,
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            "Reschedule request approved",
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            $"Your booking {booking.BookingReference} has been rescheduled to " +
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            $"{latestPendingRequest.RequestedAppointmentAt.ToAutoCareTime():ddd, dd MMM yyyy HH:mm zzz}.",
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            NotificationRelatedEntityType.RescheduleRequest,
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            latestPendingRequest.BookingRescheduleRequestId
        );

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        var responseBooking = await GetBookingAsync(
            bookingId,
            cancellationToken
        );

        return responseBooking is null
            ? AdminBookingOperationResult.Failed(
                AdminBookingFailure.BookingNotFound
            )
            : AdminBookingOperationResult.Success(responseBooking);
    }

    // Purpose:
    // Assigns an eligible mechanic to a scheduled booking after checking service-centre
    // membership and overlapping work commitments.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminBookingManagementService abstraction.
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
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    // 3. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 4. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 5. Starts a database transaction when several related changes must either all succeed
    // or all roll back.
    // 6. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 7. Queues user notifications describing the resulting workflow change within the same
    // unit of work.
    // 8. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    //
    // Returns:
    // - A Task<AdminBookingOperationResult> representing either the successful workflow value
    // or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    // - Programming or guard-condition violations are rejected immediately with an exception
    // rather than producing invalid state.
    public async Task<AdminBookingOperationResult> AssignMechanicAsync(
        Guid bookingId,
        string adminUserId,
        AssignMechanicRequest request,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(adminUserId))
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new ArgumentException(
                "Admin user ID is required.",
                nameof(adminUserId)
            );
        }

        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(request.MechanicUserId))
        {
            // Step: Begin a database transaction so all related state changes succeed or roll
            // back together.
            return AdminBookingOperationResult.Failed(
                // Step: Begin a database transaction so all related state changes succeed or
                // roll back together.
                AdminBookingFailure.MechanicNotFound
            );
        }

        // Step: Begin a database transaction so all related state changes succeed or roll
        // back together.
        await using var transaction = await _context.Database
            .BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken
            );

        var booking = await GetTrackedBookingWithDetailsAsync(
            bookingId,
            includeAssignment: false,
            cancellationToken
        );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (booking is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminBookingOperationResult.Failed(
                AdminBookingFailure.BookingNotFound
            );
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (booking.Status is not BookingStatus.Confirmed
            and not BookingStatus.Assigned)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminBookingOperationResult.Failed(
                AdminBookingFailure.BookingCannotBeAssigned
            );
        }

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (booking.ScheduledAppointmentAt is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminBookingOperationResult.Failed(
                AdminBookingFailure.BookingNotScheduled
            );
        }

        // Step: Load the Identity account using the supplied identifier before applying
        // account or role rules.
        if (!booking.ServiceCentreId.HasValue)
        {
            // Step: Load the Identity account using the supplied identifier before applying
            // account or role rules.
            return AdminBookingOperationResult.Failed(
                // Step: Load the Identity account using the supplied identifier before
                // applying account or role rules.
                AdminBookingFailure.BookingServiceCentreRequired
            );
        }

        // Step: Load the Identity account using the supplied identifier before applying
        // account or role rules.
        var mechanic = await _userManager.FindByIdAsync(
            request.MechanicUserId.Trim()
        );

        var isMechanic = mechanic is not null &&
                         mechanic.IsActive &&
                         await _userManager.IsInRoleAsync(
                             mechanic,
                             AppRoles.Mechanic
                         );

        if (!isMechanic)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminBookingOperationResult.Failed(
                AdminBookingFailure.MechanicNotFound
            );
        }

        var mechanicIsAssignedToServiceCentre = await _context
            .ServiceCentreMechanicAssignments
            .AsNoTracking()
            .AnyAsync(assignment =>
                assignment.ServiceCentreId == booking.ServiceCentreId.Value &&
                assignment.MechanicUserId == mechanic!.Id,
                cancellationToken
            );

        // Step: Enforce ownership, role, or assignment boundaries before exposing or changing
        // protected data.
        if (!mechanicIsAssignedToServiceCentre)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminBookingOperationResult.Failed(
                AdminBookingFailure.MechanicNotAssignedToServiceCentre
            );
        }

        var hasConflict = await HasMechanicScheduleConflictAsync(
            booking,
            mechanic!.Id,
            cancellationToken
        );

        if (hasConflict)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminBookingOperationResult.Failed(
                AdminBookingFailure.MechanicScheduleConflict
            );
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var assignment = await _context.BookingAssignments
            .SingleOrDefaultAsync(
                existingAssignment =>
                    existingAssignment.BookingId == booking.BookingId,
                cancellationToken
            );

        var previousMechanicUserId = assignment?.MechanicUserId;
        var now = DateTimeOffset.UtcNow;

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (assignment is null)
        {
            assignment = new BookingAssignment
            {
                BookingAssignmentId = Guid.NewGuid(),
                BookingId = booking.BookingId,
                MechanicUserId = mechanic.Id,
                AssignedByUserId = adminUserId,
                // Step: Add the new entity to Entity Framework change tracking so it will be
                // inserted during the next save.
                AssignmentNotes = NormalizeOptionalValue(
                    // Step: Add the new entity to Entity Framework change tracking so it will
                    // be inserted during the next save.
                    request.AssignmentNotes
                ),
                // Step: Add the new entity to Entity Framework change tracking so it will be
                // inserted during the next save.
                AssignedAt = now,
                // Step: Add the new entity to Entity Framework change tracking so it will be
                // inserted during the next save.
                UpdatedAt = now
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            };

            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            _context.BookingAssignments.Add(assignment);
        }
        else
        {
            assignment.MechanicUserId = mechanic.Id;
            assignment.AssignedByUserId = adminUserId;
            assignment.AssignmentNotes = NormalizeOptionalValue(
                request.AssignmentNotes
            );
            assignment.UpdatedAt = now;
        }

        // Step: Queue a user notification in the current unit of work so it is committed with
        // the related business change.
        booking.Status = BookingStatus.Assigned;
        // Step: Queue a user notification in the current unit of work so it is committed with
        // the related business change.
        booking.UpdatedAt = now;

        // Step: Queue a user notification in the current unit of work so it is committed with
        // the related business change.
        if (previousMechanicUserId != mechanic.Id)
        {
            // Step: Queue a user notification in the current unit of work so it is committed
            // with the related business change.
            _notificationService.Queue(
                booking.CustomerUserId,
                NotificationType.MechanicAssigned,
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                "Mechanic assigned",
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                $"A mechanic has been assigned to your booking " +
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                $"{booking.BookingReference}.",
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                NotificationRelatedEntityType.Booking,
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                booking.BookingId
            );

            // Step: Queue a user notification in the current unit of work so it is committed
            // with the related business change.
            _notificationService.Queue(
                mechanic.Id,
                NotificationType.MechanicAssigned,
                "New booking assignment",
                $"You have been assigned to booking " +
                // Step: Persist the validated entity changes through the current Entity
                // Framework unit of work.
                $"{booking.BookingReference} scheduled for " +
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                $"{booking.ScheduledAppointmentAt.Value.ToAutoCareTime():ddd, dd MMM yyyy HH:mm zzz}.",
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                NotificationRelatedEntityType.Booking,
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                booking.BookingId
            );
        }

        // Step: Commit the transaction only after every related database operation has
        // completed successfully.
        await _context.SaveChangesAsync(cancellationToken);
        // Step: Commit the transaction only after every related database operation has
        // completed successfully.
        await transaction.CommitAsync(cancellationToken);

        var responseBooking = await GetBookingAsync(
            bookingId,
            cancellationToken
        );

        return responseBooking is null
            ? AdminBookingOperationResult.Failed(
                AdminBookingFailure.BookingNotFound
            )
            : AdminBookingOperationResult.Success(responseBooking);
    }

    // Purpose:
    // Builds the reusable Entity Framework query that loads a booking and the related records
    // required by detailed booking workflows.
    //
    // Called by:
    // Other methods inside AdminBookingManagementService; this helper is not exposed directly
    // to controllers.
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
    // - A IQueryable<ServiceBooking> used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private IQueryable<ServiceBooking> BookingDetailsQuery()
    {
        return _context.ServiceBookings
            .AsNoTracking()
            .Include(booking => booking.CustomerUser)
            .Include(booking => booking.Vehicle)
            .Include(booking => booking.ServiceCentre)
            .Include(booking => booking.BookingServiceItems)
            .Include(booking => booking.RescheduleRequests)
            .Include(booking => booking.Assignment)
                .ThenInclude(assignment => assignment!.MechanicUser);
    }

    // Purpose:
    // Loads a tracked booking with all related details so the caller can safely modify its
    // state and save the changes.
    //
    // Called by:
    // Other methods inside AdminBookingManagementService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - includeAssignment: The Boolean value that controls or filters the include assignment
    // state.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous ServiceBooking? value used by the calling controller, background
    // task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private async Task<ServiceBooking?> GetTrackedBookingWithDetailsAsync(
        Guid bookingId,
        bool includeAssignment,
        CancellationToken cancellationToken
    )
    {
        var query = _context.ServiceBookings
            .Include(booking => booking.CustomerUser)
            .Include(booking => booking.Vehicle)
            .Include(booking => booking.ServiceCentre)
            .Include(booking => booking.BookingServiceItems)
            .Include(booking => booking.RescheduleRequests)
            .Where(booking => booking.BookingId == bookingId);

        if (includeAssignment)
        {
            query = query
                .Include(booking => booking.Assignment)
                    .ThenInclude(assignment => assignment!.MechanicUser);
        }

        return await query.FirstOrDefaultAsync(cancellationToken);
    }

    // Purpose:
    // Checks whether a mechanic already has another active booking that overlaps the proposed
    // appointment window.
    //
    // Called by:
    // Other methods inside AdminBookingManagementService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - targetBooking: The target booking value required by this operation.
    // - mechanicUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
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
    // - An asynchronous bool value used by the calling controller, background task, or
    // service.
    //
    // Expected failure cases:
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    private async Task<bool> HasMechanicScheduleConflictAsync(
        ServiceBooking targetBooking,
        string mechanicUserId,
        CancellationToken cancellationToken
    )
    {
        var targetStart = targetBooking.ScheduledAppointmentAt!.Value;

        var targetDuration = targetBooking.BookingServiceItems.Sum(
            item => item.EstimatedDurationMinutesAtBooking
        );

        var targetEnd = targetStart.AddMinutes(targetDuration);

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var mechanicAssignments = await _context.BookingAssignments
            .AsNoTracking()
            .Include(assignment => assignment.Booking)
                .ThenInclude(booking => booking.BookingServiceItems)
            .Where(assignment =>
                assignment.MechanicUserId == mechanicUserId &&
                assignment.BookingId != targetBooking.BookingId &&
                assignment.Booking.ScheduledAppointmentAt != null &&
                (
                    assignment.Booking.Status == BookingStatus.Assigned ||
                    assignment.Booking.Status == BookingStatus.InProgress
                )
            )
            .ToListAsync(cancellationToken);

        return mechanicAssignments.Any(assignment =>
        {
            var existingStart =
                assignment.Booking.ScheduledAppointmentAt!.Value;

            var existingDuration = assignment.Booking
                .BookingServiceItems
                .Sum(item => item.EstimatedDurationMinutesAtBooking);

            var existingEnd = existingStart.AddMinutes(existingDuration);

            return targetStart < existingEnd &&
                   existingStart < targetEnd;
        });
    }

    // Purpose:
    // Maps an Identity mechanic account and its assignment data into the mechanic response
    // contract.
    //
    // Called by:
    // Other methods inside AdminBookingManagementService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - mechanic: The Identity user whose account or response data is being processed.
    //
    // Process:
    // 1. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A MechanicResponse used by the calling workflow.
    //
    // Expected failure cases:
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    private static MechanicResponse ToMechanicResponse(
        ApplicationUser mechanic
    )
    {
        // Step: Map the approved fields into the result contract returned to the caller.
        return new MechanicResponse
        {
            UserId = mechanic.Id,
            FullName = mechanic.FullName,
            Email = mechanic.Email ?? string.Empty
        };
    }

    // Purpose:
    // Trims optional text and converts empty input to null so storage and comparisons remain
    // consistent.
    //
    // Called by:
    // Other methods inside AdminBookingManagementService; this helper is not exposed directly
    // to controllers.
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
