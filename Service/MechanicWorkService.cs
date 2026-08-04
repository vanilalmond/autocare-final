using AutoCare.Data;
using AutoCare.Models;
using AutoCare.Models.Enums;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace AutoCare.Services;

// Type overview:
// Implements mechanic booking access, work start, progress updates, completion, and
// reserved-part deduction.
public class MechanicWorkService : IMechanicWorkService
{
    private readonly ApplicationDbContext _context;
    private readonly INotificationService _notificationService;
    private readonly IInventoryTransactionService _transactionService;

    // Purpose:
    // Initializes MechanicWorkService and retains the injected dependencies required to
    // perform its work. Implements mechanic booking access, work start, progress updates,
    // completion, and reserved-part deduction.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates MechanicWorkService.
    //
    // Inputs:
    // - context: The Entity Framework Core database context used for AutoCare queries and
    // persistence.
    // - notificationService: An injected application abstraction responsible for the related
    // workflow or external integration.
    // - transactionService: The inventory transaction entity being mapped or returned.
    //
    // Process:
    // 1. Stores dependencies supplied by ASP.NET Core dependency injection so later
    // operations can reuse the configured database, Identity, notification, email, logging,
    // or storage components.
    // 2. Queues user notifications describing the resulting workflow change within the same
    // unit of work.
    //
    // Returns:
    // - A fully initialized MechanicWorkService instance ready to execute service operations.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public MechanicWorkService(
        ApplicationDbContext context,
        INotificationService notificationService,
        IInventoryTransactionService transactionService
    )
    {
        // Step: Retain the injected context dependency so later operations can reuse the
        // configured component.
        _context = context;
        // Step: Retain the injected notification service dependency so later operations can
        // reuse the configured component.
        _notificationService = notificationService;
        // Step: Retain the injected transaction service dependency so later operations can
        // reuse the configured component.
        _transactionService = transactionService;
    }

    // Purpose:
    // Retrieves active bookings assigned to the authenticated mechanic with the details
    // needed by the mechanic work queue.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IMechanicWorkService abstraction.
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
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous MechanicAssignedBookingsPage value used by the calling controller,
    // background task, or service.
    //
    // Expected failure cases:
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    public async Task<MechanicAssignedBookingsPage>
        GetMyAssignedBookingsAsync(
            string mechanicUserId,
            BookingStatus? status,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default
        )
    {
        pageNumber = Math.Max(pageNumber, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = AssignedBookingDetailsQuery(mechanicUserId);

        if (status.HasValue)
        {
            query = query.Where(booking => booking.Status == status.Value);
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var bookings = await query
            .OrderBy(booking => booking.ScheduledAppointmentAt)
            .ThenByDescending(booking => booking.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        // Step: Map the approved fields into the result contract returned to the caller.
        return new MechanicAssignedBookingsPage
        {
            Items = bookings,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    // Purpose:
    // Retrieves one booking after confirming that it is assigned to the authenticated
    // mechanic.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IMechanicWorkService abstraction.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - mechanicUserId: The authenticated application user ID used for ownership,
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
    // - An asynchronous ServiceBooking? value used by the calling controller, background
    // task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public async Task<ServiceBooking?> GetAssignedBookingAsync(
        Guid bookingId,
        string mechanicUserId,
        CancellationToken cancellationToken = default
    )
    {
        return await AssignedBookingDetailsQuery(mechanicUserId)
            .FirstOrDefaultAsync(
                booking => booking.BookingId == bookingId,
                cancellationToken
            );
    }

    // Purpose:
    // Moves an assigned booking into in-progress state after validating the mechanic
    // assignment and current booking status.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IMechanicWorkService abstraction.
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
    // - A Task<MechanicWorkOperationResult> representing either the successful workflow value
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
    public async Task<MechanicWorkOperationResult> StartAsync(
        Guid bookingId,
        string mechanicUserId,
        string? notes,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var normalizedNotes = NormalizeWorkNotes(notes);

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (normalizedNotes is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MechanicWorkOperationResult.Failed(
                MechanicWorkFailure.InvalidWorkNotes
            );
        }

        var booking = await GetAssignedBookingForWorkAsync(
            bookingId,
            mechanicUserId,
            cancellationToken
        );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (booking is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MechanicWorkOperationResult.Failed(
                MechanicWorkFailure.AssignedBookingNotFound
            );
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (booking.Status != BookingStatus.Assigned)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MechanicWorkOperationResult.Failed(
                MechanicWorkFailure.BookingCannotBeStarted
            );
        }

        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        var now = DateTimeOffset.UtcNow;

        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        booking.Status = BookingStatus.InProgress;
        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        booking.UpdatedAt = now;

        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        _context.ServiceProgressUpdates.Add(
            new ServiceProgressUpdate
            {
                ServiceProgressUpdateId = Guid.NewGuid(),
                BookingId = booking.BookingId,
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                MechanicUserId = mechanicUserId,
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                Status = BookingStatus.InProgress,
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                Notes = normalizedNotes,
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                CreatedAt = now
            }
        );

        // Step: Queue a user notification in the current unit of work so it is committed with
        // the related business change.
        _notificationService.Queue(
            booking.CustomerUserId,
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            NotificationType.ServiceStarted,
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            "Service started",
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            $"Work has started on your booking {booking.BookingReference}.",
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

        var responseBooking = await GetAssignedBookingAsync(
            bookingId,
            mechanicUserId,
            cancellationToken
        );

        return responseBooking is null
            ? MechanicWorkOperationResult.Failed(
                MechanicWorkFailure.AssignedBookingNotFound
            )
            : MechanicWorkOperationResult.Success(responseBooking);
    }

    // Purpose:
    // Adds a mechanic progress update to an in-progress booking and notifies the customer of
    // the latest work status.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IMechanicWorkService abstraction.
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
    // - A Task<MechanicWorkOperationResult> representing either the successful workflow value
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
    public async Task<MechanicWorkOperationResult> AddProgressAsync(
        Guid bookingId,
        string mechanicUserId,
        string? notes,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var normalizedNotes = NormalizeWorkNotes(notes);

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (normalizedNotes is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MechanicWorkOperationResult.Failed(
                MechanicWorkFailure.InvalidWorkNotes
            );
        }

        var booking = await GetAssignedBookingForWorkAsync(
            bookingId,
            mechanicUserId,
            cancellationToken
        );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (booking is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MechanicWorkOperationResult.Failed(
                MechanicWorkFailure.AssignedBookingNotFound
            );
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (booking.Status != BookingStatus.InProgress)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MechanicWorkOperationResult.Failed(
                MechanicWorkFailure.BookingNotInProgress
            );
        }

        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        var now = DateTimeOffset.UtcNow;

        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        booking.UpdatedAt = now;

        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        _context.ServiceProgressUpdates.Add(
            new ServiceProgressUpdate
            {
                ServiceProgressUpdateId = Guid.NewGuid(),
                BookingId = booking.BookingId,
                // Step: Persist the validated entity changes through the current Entity
                // Framework unit of work.
                MechanicUserId = mechanicUserId,
                // Step: Persist the validated entity changes through the current Entity
                // Framework unit of work.
                Status = BookingStatus.InProgress,
                // Step: Persist the validated entity changes through the current Entity
                // Framework unit of work.
                Notes = normalizedNotes,
                // Step: Persist the validated entity changes through the current Entity
                // Framework unit of work.
                CreatedAt = now
            }
        );

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        var responseBooking = await GetAssignedBookingAsync(
            bookingId,
            mechanicUserId,
            cancellationToken
        );

        return responseBooking is null
            ? MechanicWorkOperationResult.Failed(
                MechanicWorkFailure.AssignedBookingNotFound
            )
            : MechanicWorkOperationResult.Success(responseBooking);
    }

    // Purpose:
    // Completes mechanic work, validates completion details, deducts reserved parts, updates
    // booking state, and notifies the customer.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IMechanicWorkService abstraction.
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
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 3. Starts a database transaction when several related changes must either all succeed
    // or all roll back.
    // 4. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 5. Queues user notifications describing the resulting workflow change within the same
    // unit of work.
    // 6. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 7. Commits the transaction only after all related database operations complete
    // successfully.
    // 8. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<MechanicWorkOperationResult> representing either the successful workflow value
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
    public async Task<MechanicWorkOperationResult> CompleteAsync(
        Guid bookingId,
        string mechanicUserId,
        string? notes,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var normalizedNotes = NormalizeWorkNotes(notes);

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (normalizedNotes is null)
        {
            // Step: Begin a database transaction so all related state changes succeed or roll
            // back together.
            return MechanicWorkOperationResult.Failed(
                // Step: Begin a database transaction so all related state changes succeed or
                // roll back together.
                MechanicWorkFailure.InvalidWorkNotes
            );
        }

        // Step: Begin a database transaction so all related state changes succeed or roll
        // back together.
        await using var databaseTransaction = await _context.Database
            .BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken
            );

        var booking = await GetAssignedBookingForCompletionAsync(
            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            bookingId,
            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            mechanicUserId,
            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            cancellationToken
        );

        // Step: Roll back the transaction so a partial workflow change is not left in the
        // database.
        if (booking is null)
        {
            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            await databaseTransaction.RollbackAsync(cancellationToken);

            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            return MechanicWorkOperationResult.Failed(
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                MechanicWorkFailure.AssignedBookingNotFound
            );
        }

        // Step: Roll back the transaction so a partial workflow change is not left in the
        // database.
        if (booking.Status != BookingStatus.InProgress)
        {
            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            await databaseTransaction.RollbackAsync(cancellationToken);

            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MechanicWorkOperationResult.Failed(
                MechanicWorkFailure.BookingCannotBeCompleted
            );
        }

        // Step: Roll back the transaction so a partial workflow change is not left in the
        // database.
        var deductionFailure = DeductReservedParts(
            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            booking,
            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            mechanicUserId
        );

        // Step: Roll back the transaction so a partial workflow change is not left in the
        // database.
        if (deductionFailure != MechanicWorkFailure.None)
        {
            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            await databaseTransaction.RollbackAsync(cancellationToken);

            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return MechanicWorkOperationResult.Failed(deductionFailure);
        }

        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        var now = DateTimeOffset.UtcNow;

        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        booking.Status = BookingStatus.Completed;
        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        booking.UpdatedAt = now;

        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        _context.ServiceProgressUpdates.Add(
            new ServiceProgressUpdate
            {
                ServiceProgressUpdateId = Guid.NewGuid(),
                BookingId = booking.BookingId,
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                MechanicUserId = mechanicUserId,
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                Status = BookingStatus.Completed,
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                Notes = normalizedNotes,
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                CreatedAt = now
            }
        );

        // Step: Queue a user notification in the current unit of work so it is committed with
        // the related business change.
        _notificationService.Queue(
            booking.CustomerUserId,
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            NotificationType.ServiceCompleted,
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            "Service completed",
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            $"Your service for booking {booking.BookingReference} has been completed.",
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            NotificationRelatedEntityType.Booking,
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            booking.BookingId
        );

        // Step: Commit the transaction only after every related database operation has
        // completed successfully.
        await _context.SaveChangesAsync(cancellationToken);
        // Step: Commit the transaction only after every related database operation has
        // completed successfully.
        await databaseTransaction.CommitAsync(cancellationToken);

        var responseBooking = await GetAssignedBookingAsync(
            bookingId,
            mechanicUserId,
            cancellationToken
        );

        return responseBooking is null
            ? MechanicWorkOperationResult.Failed(
                MechanicWorkFailure.AssignedBookingNotFound
            )
            : MechanicWorkOperationResult.Success(responseBooking);
    }

    // Purpose:
    // Builds the reusable query for mechanic-assigned bookings and their related customer,
    // vehicle, service, centre, and work data.
    //
    // Called by:
    // Other methods inside MechanicWorkService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - mechanicUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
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
    private IQueryable<ServiceBooking> AssignedBookingDetailsQuery(
        string mechanicUserId
    )
    {
        return _context.ServiceBookings
            .AsNoTracking()
            .Include(booking => booking.CustomerUser)
            .Include(booking => booking.Vehicle)
            .Include(booking => booking.BookingServiceItems)
            .Include(booking => booking.ProgressUpdates)
                .ThenInclude(update => update.MechanicUser)
            .Where(booking =>
                _context.BookingAssignments.Any(assignment =>
                    assignment.BookingId == booking.BookingId &&
                    assignment.MechanicUserId == mechanicUserId
                )
            );
    }

    // Purpose:
    // Loads a tracked booking for a mechanic work-state update after enforcing assignment
    // ownership.
    //
    // Called by:
    // Other methods inside MechanicWorkService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - mechanicUserId: The authenticated application user ID used for ownership,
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
    // - An asynchronous ServiceBooking? value used by the calling controller, background
    // task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private async Task<ServiceBooking?> GetAssignedBookingForWorkAsync(
        Guid bookingId,
        string mechanicUserId,
        CancellationToken cancellationToken
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        return await _context.ServiceBookings
            .Include(booking => booking.CustomerUser)
            .Include(booking => booking.Vehicle)
            .Include(booking => booking.BookingServiceItems)
            .FirstOrDefaultAsync(booking =>
                booking.BookingId == bookingId &&
                _context.BookingAssignments.Any(assignment =>
                    assignment.BookingId == booking.BookingId &&
                    assignment.MechanicUserId == mechanicUserId
                ),
                cancellationToken
            );
    }

    // Purpose:
    // Loads a tracked booking with recommendations and reserved items required to complete
    // the work safely.
    //
    // Called by:
    // Other methods inside MechanicWorkService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - mechanicUserId: The authenticated application user ID used for ownership,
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
    // - An asynchronous ServiceBooking? value used by the calling controller, background
    // task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private async Task<ServiceBooking?> GetAssignedBookingForCompletionAsync(
        Guid bookingId,
        string mechanicUserId,
        CancellationToken cancellationToken
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        return await _context.ServiceBookings
            .Include(booking => booking.CustomerUser)
            .Include(booking => booking.Vehicle)
            .Include(booking => booking.BookingServiceItems)
            .Include(booking => booking.AdditionalRepairRecommendations)
                .ThenInclude(recommendation => recommendation.Items)
                    .ThenInclude(item => item.PartReservation)
                        .ThenInclude(reservation =>
                            reservation!.ServiceCentreInventory
                        )
            .FirstOrDefaultAsync(booking =>
                booking.BookingId == bookingId &&
                _context.BookingAssignments.Any(assignment =>
                    assignment.BookingId == booking.BookingId &&
                    assignment.MechanicUserId == mechanicUserId
                ),
                cancellationToken
            );
    }

    // Purpose:
    // Converts reserved recommendation quantities into final stock deductions when the
    // booking is completed.
    //
    // Called by:
    // Other methods inside MechanicWorkService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - booking: The booking entity being mapped, validated, or changed.
    // - mechanicUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    //
    // Process:
    // 1. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 2. Applies the related inventory movement through the shared transaction service so
    // quantities and audit history remain consistent.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A MechanicWorkFailure used by the calling workflow.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    private MechanicWorkFailure DeductReservedParts(
        ServiceBooking booking,
        string mechanicUserId
    )
    {
        var approvedRecommendations = booking
            .AdditionalRepairRecommendations
            .Where(recommendation =>
                recommendation.Status ==
                    AdditionalRepairRecommendationStatus.Approved
            )
            .ToList();

        foreach (var recommendation in approvedRecommendations)
        {
            foreach (var item in recommendation.Items)
            {
                if (item.ItemType != AdditionalRepairItemType.Part ||
                    !item.PartId.HasValue)
                {
                    continue;
                }

                var reservation = item.PartReservation;

                // Step: Stop the workflow when a required record or value is unavailable
                // within the permitted scope.
                if (reservation is null ||
                    reservation.Status !=
                        AdditionalRepairPartReservationStatus.Reserved)
                {
                    return MechanicWorkFailure
                        .PartReservationNotAvailable;
                }

                try
                {
                    _transactionService.RecordStockDeduction(
                        reservation.ServiceCentreInventory,
                        reservation.QuantityReserved,
                        booking.BookingId,
                        recommendation.AdditionalRepairRecommendationId,
                        mechanicUserId,
                        $"Deducted after completion of booking " +
                        $"{booking.BookingReference}."
                    );
                }
                catch (InvalidOperationException)
                {
                    return MechanicWorkFailure.InventoryUnavailable;
                }

                // Step: Apply the validated workflow-state change and record the
                // corresponding lifecycle information.
                reservation.Status =
                    AdditionalRepairPartReservationStatus.Deducted;
                reservation.DeductedAt = DateTimeOffset.UtcNow;
                reservation.UpdatedAt = DateTimeOffset.UtcNow;
            }
        }

        return MechanicWorkFailure.None;
    }

    // Purpose:
    // Trims optional mechanic notes and converts blank input to null.
    //
    // Called by:
    // Other methods inside MechanicWorkService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - notes: The notes value required by this operation.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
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
    private static string? NormalizeWorkNotes(string? notes)
    {
        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(notes))
        {
            return null;
        }

        var normalizedNotes = notes.Trim();

        return normalizedNotes.Length >= 3
            ? normalizedNotes
            : null;
    }
}
