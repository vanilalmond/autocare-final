using AutoCare.Data;
using AutoCare.DTOs.RepairRecommendations;
using AutoCare.Models;
using AutoCare.Models.Enums;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace AutoCare.Services;

// Type overview:
// Implements mechanic repair recommendations, customer decisions, part availability,
// reservation, release, and recommendation access control.
public class RepairRecommendationService : IRepairRecommendationService
{
    private readonly ApplicationDbContext _context;
    private readonly INotificationService _notificationService;
    private readonly IInventoryTransactionService _transactionService;

    // Purpose:
    // Initializes RepairRecommendationService and retains the injected dependencies required
    // to perform its work. Implements mechanic repair recommendations, customer decisions,
    // part availability, reservation, release, and recommendation access control.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates RepairRecommendationService.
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
    // - A fully initialized RepairRecommendationService instance ready to execute service
    // operations.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public RepairRecommendationService(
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
    // Retrieves repair recommendations for a booking after confirming that the booking is
    // assigned to the mechanic.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IRepairRecommendationService abstraction.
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
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<RepairRecommendationReadResult< IReadOnlyList<AdditionalRepairRecommendation>
    // >> representing either the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public async Task<RepairRecommendationReadResult<
        IReadOnlyList<AdditionalRepairRecommendation>
    >> GetMechanicBookingRecommendationsAsync(
        Guid bookingId,
        string mechanicUserId,
        CancellationToken cancellationToken = default
    )
    {
        var bookingFailure = await GetMechanicBookingAccessFailureAsync(
            bookingId,
            mechanicUserId,
            cancellationToken
        );

        if (bookingFailure != RepairRecommendationFailure.None)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return RepairRecommendationReadResult<
                IReadOnlyList<AdditionalRepairRecommendation>
            >.Failed(bookingFailure);
        }

        var recommendations = await RecommendationDetailsQuery()
            .Where(recommendation =>
                recommendation.BookingId == bookingId &&
                recommendation.CreatedByMechanicUserId == mechanicUserId
            )
            .OrderByDescending(recommendation => recommendation.CreatedAt)
            .ToListAsync(cancellationToken);

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return RepairRecommendationReadResult<
            IReadOnlyList<AdditionalRepairRecommendation>
        >.Success(recommendations);
    }

    // Purpose:
    // Retrieves active parts and available quantities at the assigned booking’s service
    // centre for recommendation creation.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IRepairRecommendationService abstraction.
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
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 5. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<RepairRecommendationReadResult<
    // IReadOnlyList<AvailableServiceCentrePartResponse> >> representing either the successful
    // workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    public async Task<RepairRecommendationReadResult<
        IReadOnlyList<AvailableServiceCentrePartResponse>
    >> GetAvailablePartsForMechanicAsync(
        Guid bookingId,
        string mechanicUserId,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var booking = await _context.ServiceBookings
            .AsNoTracking()
            .FirstOrDefaultAsync(existingBooking =>
                existingBooking.BookingId == bookingId,
                cancellationToken
            );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (booking is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return RepairRecommendationReadResult<
                IReadOnlyList<AvailableServiceCentrePartResponse>
            >.Failed(RepairRecommendationFailure.BookingNotFound);
        }

        var assignedToMechanic = await IsBookingAssignedToMechanicAsync(
            bookingId,
            mechanicUserId,
            cancellationToken
        );

        if (!assignedToMechanic)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return RepairRecommendationReadResult<
                IReadOnlyList<AvailableServiceCentrePartResponse>
            >.Failed(RepairRecommendationFailure.BookingNotAssignedToMechanic);
        }

        if (!booking.ServiceCentreId.HasValue)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return RepairRecommendationReadResult<
                IReadOnlyList<AvailableServiceCentrePartResponse>
            >.Failed(RepairRecommendationFailure.BookingServiceCentreRequired);
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var parts = await _context.ServiceCentreInventories
            .AsNoTracking()
            .Include(inventory => inventory.Part)
            .Where(inventory =>
                inventory.ServiceCentreId == booking.ServiceCentreId.Value &&
                inventory.Part.IsActive &&
                inventory.QuantityInStock - inventory.ReservedQuantity > 0
            )
            .OrderBy(inventory => inventory.Part.Name)
            .ThenBy(inventory => inventory.Part.PartNumber)
            .Select(inventory => new AvailableServiceCentrePartResponse
            {
                PartId = inventory.PartId,
                PartNumber = inventory.Part.PartNumber,
                PartName = inventory.Part.Name,
                Category = inventory.Part.Category,
                UnitPrice = inventory.Part.UnitPrice,
                QuantityInStock = inventory.QuantityInStock,
                ReservedQuantity = inventory.ReservedQuantity,
                AvailableQuantity = inventory.QuantityInStock -
                    inventory.ReservedQuantity
            })
            .ToListAsync(cancellationToken);

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return RepairRecommendationReadResult<
            IReadOnlyList<AvailableServiceCentrePartResponse>
        >.Success(parts);
    }

    // Purpose:
    // Creates a repair recommendation and requested part items after validating mechanic
    // access, booking state, part data, and estimated totals.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IRepairRecommendationService abstraction.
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
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 3. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 4. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 5. Queues user notifications describing the resulting workflow change within the same
    // unit of work.
    // 6. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 7. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 8. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<RepairRecommendationResult> representing either the successful workflow value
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
    public async Task<RepairRecommendationResult> CreateForMechanicAsync(

        Guid bookingId,
        string mechanicUserId,
        CreateRepairRecommendationRequest request,
        CancellationToken cancellationToken = default
    )
    {

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var booking = await _context.ServiceBookings
            .FirstOrDefaultAsync(existingBooking =>existingBooking.BookingId == bookingId,cancellationToken);
        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (booking is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return RepairRecommendationResult.Failed(RepairRecommendationFailure.BookingNotFound
            );
        }
        var assignedToMechanic = await IsBookingAssignedToMechanicAsync(bookingId,mechanicUserId,cancellationToken);
        if (!assignedToMechanic)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return RepairRecommendationResult.Failed(RepairRecommendationFailure.BookingNotAssignedToMechanic);
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (booking.Status != BookingStatus.InProgress)
        {return RepairRecommendationResult.Failed(
                RepairRecommendationFailure.BookingNotInProgress);
        }

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (request.Items is null || request.Items.Count == 0)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return RepairRecommendationResult.Failed(
                RepairRecommendationFailure.NoRecommendationItems
            );
        }

        var itemFailure = ValidateRequestedItems(request.Items);

        if (itemFailure != RepairRecommendationFailure.None)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return RepairRecommendationResult.Failed(itemFailure);
        }

        var partItemRequests = request.Items
            .Where(item => item.ItemType == AdditionalRepairItemType.Part)
            .ToList();

        var requestedPartIds = partItemRequests
            .Select(item => item.PartId!.Value)
            .Distinct()
            .ToList();

        if (requestedPartIds.Count > 0)
        {
            if (!booking.ServiceCentreId.HasValue)
            {
                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return RepairRecommendationResult.Failed(
                    RepairRecommendationFailure.BookingServiceCentreRequired
                );
            }

            // Step: Query the required database records using the ownership, status, and
            // relationship filters defined by this workflow.
            var inventoryItems = await _context.ServiceCentreInventories
                .AsNoTracking()
                .Include(inventory => inventory.Part)
                .Where(inventory =>
                    inventory.ServiceCentreId == booking.ServiceCentreId.Value &&
                    requestedPartIds.Contains(inventory.PartId)
                )
                .ToListAsync(cancellationToken);

            // Step: Enforce the allowed workflow state before applying the requested
            // transition.
            if (inventoryItems.Count != requestedPartIds.Count ||
                inventoryItems.Any(inventory => !inventory.Part.IsActive))
            {
                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return RepairRecommendationResult.Failed(
                    RepairRecommendationFailure.PartUnavailableAtServiceCentre
                );
            }

        }

        var now = DateTimeOffset.UtcNow;

        var items = request.Items
            .Select(item =>
            {
                var lineTotal = Math.Round(
                    item.Quantity * item.UnitEstimatedPrice,
                    2,
                    MidpointRounding.AwayFromZero
                );

                return new AdditionalRepairRecommendationItem
                {
                    ItemType = item.ItemType,
                    PartId = item.ItemType == AdditionalRepairItemType.Part
                        ? item.PartId
                        : null,
                    Description = item.Description.Trim(),
                    Quantity = item.Quantity,
                    UnitEstimatedPrice = item.UnitEstimatedPrice,
                    EstimatedLineTotal = lineTotal,
                    CreatedAt = now
                };
            })
            .ToList();

        var estimatedTotalAmount = items.Sum(item => item.EstimatedLineTotal);

        if (estimatedTotalAmount <= 0)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return RepairRecommendationResult.Failed(
                RepairRecommendationFailure.InvalidRecommendationTotal
            );
        }

        var recommendation = new AdditionalRepairRecommendation
        {
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            BookingId = bookingId,CreatedByMechanicUserId = mechanicUserId,
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            Title = request.Title.Trim(),
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            MechanicNotes = NormalizeOptionalValue(request.MechanicNotes),
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            EstimatedTotalAmount = estimatedTotalAmount,
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            Status = AdditionalRepairRecommendationStatus.PendingCustomerApproval,
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            CreatedAt = now,UpdatedAt = now,Items = items};
        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        _context.AdditionalRepairRecommendations.Add(recommendation);
        // Step: Queue a user notification in the current unit of work so it is committed with
        // the related business change.
        _notificationService.Queue(
            booking.CustomerUserId,
            NotificationType.RepairRecommendationCreated,
            "Additional repair approval needed",
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            $"A mechanic has recommended additional work for booking " +
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            $"{booking.BookingReference}. Estimated amount: " +
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            $"RM {estimatedTotalAmount:0.00}.",
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            NotificationRelatedEntityType.RepairRecommendation,
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            recommendation.AdditionalRepairRecommendationId
        );

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        var createdRecommendation = await RecommendationDetailsQuery()
            .FirstAsync(existingRecommendation =>
                existingRecommendation.AdditionalRepairRecommendationId ==
                    recommendation.AdditionalRepairRecommendationId,
                cancellationToken
            );

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return RepairRecommendationResult.Success(createdRecommendation);
    }

    // Purpose:
    // Cancels a pending mechanic recommendation and records the cancellation reason when the
    // current state permits it.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IRepairRecommendationService abstraction.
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
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 3. Starts a database transaction when several related changes must either all succeed
    // or all roll back.
    // 4. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 5. Applies the related inventory movement through the shared transaction service so
    // quantities and audit history remain consistent.
    // 6. Queues user notifications describing the resulting workflow change within the same
    // unit of work.
    // 7. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 8. Commits the transaction only after all related database operations complete
    // successfully.
    //
    // Returns:
    // - A Task<RepairRecommendationResult> representing either the successful workflow value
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
    public async Task<RepairRecommendationResult> CancelForMechanicAsync(
        Guid bookingId,
        Guid recommendationId,
        string mechanicUserId,
        CancelRepairRecommendationRequest request,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Begin a database transaction so all related state changes succeed or roll
        // back together.
        await using var databaseTransaction = await _context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        try
        {
            // Step: Query the required database records using the ownership, status, and
            // relationship filters defined by this workflow.
            var recommendation = await _context.AdditionalRepairRecommendations
                .Include(existingRecommendation => existingRecommendation.Booking)
                    .ThenInclude(booking => booking.Vehicle)
                .Include(existingRecommendation =>
                    existingRecommendation.CreatedByMechanicUser
                )
                .Include(existingRecommendation => existingRecommendation.Items)
                    .ThenInclude(item => item.Part)
                .Include(existingRecommendation => existingRecommendation.Items)
                    .ThenInclude(item => item.PartReservation)
                        .ThenInclude(reservation =>
                            reservation!.ServiceCentreInventory
                        )
                .FirstOrDefaultAsync(existingRecommendation =>
                    existingRecommendation.AdditionalRepairRecommendationId ==
                        recommendationId &&
                    existingRecommendation.BookingId == bookingId &&
                    // Step: Roll back the transaction so a partial workflow change is not
                    // left in the database.
                    existingRecommendation.CreatedByMechanicUserId ==
                        // Step: Roll back the transaction so a partial workflow change is not
                        // left in the database.
                        mechanicUserId,
                    // Step: Roll back the transaction so a partial workflow change is not
                    // left in the database.
                    cancellationToken
                );

            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            if (recommendation is null)
            {
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                await databaseTransaction.RollbackAsync(cancellationToken);

                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return RepairRecommendationResult.Failed(
                    RepairRecommendationFailure.RecommendationNotFound
                );
            }

            var assignedToMechanic = await IsBookingAssignedToMechanicAsync(
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                bookingId,
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                mechanicUserId,
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                cancellationToken
            );

            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            if (!assignedToMechanic)
            {
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                await databaseTransaction.RollbackAsync(cancellationToken);

                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return RepairRecommendationResult.Failed(
                    // Step: Roll back the transaction so a partial workflow change is not
                    // left in the database.
                    RepairRecommendationFailure.BookingNotAssignedToMechanic
                );
            }

            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            if (recommendation.Booking.Status is BookingStatus.Completed or
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                BookingStatus.Cancelled or BookingStatus.Rejected)
            {
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                await databaseTransaction.RollbackAsync(cancellationToken);

                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return RepairRecommendationResult.Failed(
                    RepairRecommendationFailure.BookingCannotChangeRecommendation
                );
            }

            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            if (recommendation.Status is
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                AdditionalRepairRecommendationStatus.Rejected or
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                AdditionalRepairRecommendationStatus.Cancelled)
            {
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                await databaseTransaction.RollbackAsync(cancellationToken);

                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return RepairRecommendationResult.Failed(
                    RepairRecommendationFailure.RecommendationCannotBeCancelled
                );
            }

            // Step: Normalize the submitted value before uniqueness checks, comparisons, or
            // persistence.
            var cancellationNotes = NormalizeOptionalValue(request.Notes);

            // Step: Enforce the allowed workflow state before applying the requested
            // transition.
            if (recommendation.Status ==
                AdditionalRepairRecommendationStatus.Approved)
            {
                var activeReservations = recommendation.Items
                    .Select(item => item.PartReservation)
                    .Where(reservation =>
                        reservation is not null &&
                        reservation.Status ==
                            AdditionalRepairPartReservationStatus.Reserved
                    )
                    .Cast<AdditionalRepairPartReservation>()
                    .ToList();

                foreach (var reservation in activeReservations)
                {
                    _transactionService.RecordReservationRelease(
                        reservation.ServiceCentreInventory,
                        reservation.QuantityReserved,
                        recommendation.BookingId,
                        recommendation.AdditionalRepairRecommendationId,
                        mechanicUserId,
                        BuildReservationNote(
                            "Reservation released because the repair recommendation was cancelled.",
                            cancellationNotes
                        )
                    );

                    // Step: Apply the validated workflow-state change and record the
                    // corresponding lifecycle information.
                    reservation.Status =
                        AdditionalRepairPartReservationStatus.Released;
                    reservation.ReleasedAt = DateTimeOffset.UtcNow;
                    reservation.UpdatedAt = DateTimeOffset.UtcNow;
                }
            }

            // Step: Queue a user notification in the current unit of work so it is committed
            // with the related business change.
            recommendation.Status =
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                AdditionalRepairRecommendationStatus.Cancelled;
            // Step: Queue a user notification in the current unit of work so it is committed
            // with the related business change.
            recommendation.UpdatedAt = DateTimeOffset.UtcNow;

            // Step: Queue a user notification in the current unit of work so it is committed
            // with the related business change.
            _notificationService.Queue(
                recommendation.Booking.CustomerUserId,
                NotificationType.System,
                // Step: Persist the validated entity changes through the current Entity
                // Framework unit of work.
                "Repair recommendation cancelled",
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                $"The additional repair recommendation \"{recommendation.Title}\" " +
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                $"for booking {recommendation.Booking.BookingReference} was cancelled.",
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                NotificationRelatedEntityType.RepairRecommendation,
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                recommendation.AdditionalRepairRecommendationId
            );

            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            await _context.SaveChangesAsync(cancellationToken);
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            await databaseTransaction.CommitAsync(cancellationToken);

            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            return RepairRecommendationResult.Success(recommendation);
        }
        // Step: Roll back the transaction so a partial workflow change is not left in the
        // database.
        catch (InvalidOperationException)
        {
            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            await databaseTransaction.RollbackAsync(cancellationToken);

            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return RepairRecommendationResult.Failed(
                RepairRecommendationFailure.InventoryReservationUnavailable
            );
        }
    }

    // Purpose:
    // Retrieves repair recommendations belonging to the authenticated customer across their
    // bookings.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IRepairRecommendationService abstraction.
    //
    // Inputs:
    // - customerUserId: The authenticated application user ID used for ownership,
    // authorization, or audit attribution.
    // - status: An optional status filter or the requested workflow status.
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
    // - An asynchronous IReadOnlyList<AdditionalRepairRecommendation> value used by the
    // calling controller, background task, or service.
    //
    // Expected failure cases:
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    public async Task<IReadOnlyList<AdditionalRepairRecommendation>>
        GetCustomerRecommendationsAsync(
            string customerUserId,
            AdditionalRepairRecommendationStatus? status,
            CancellationToken cancellationToken = default
        )
    {
        var query = RecommendationDetailsQuery()
            .Where(recommendation =>
                recommendation.Booking.CustomerUserId == customerUserId
            );

        if (status.HasValue)
        {
            query = query.Where(recommendation =>
                recommendation.Status == status.Value
            );
        }

        return await query
            .OrderByDescending(recommendation => recommendation.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    // Purpose:
    // Retrieves one recommendation after enforcing customer ownership.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IRepairRecommendationService abstraction.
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
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous AdditionalRepairRecommendation? value used by the calling controller,
    // background task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public async Task<AdditionalRepairRecommendation?>
        GetCustomerRecommendationAsync(
            Guid recommendationId,
            string customerUserId,
            CancellationToken cancellationToken = default
        )
    {
        return await RecommendationDetailsQuery()
            .FirstOrDefaultAsync(existingRecommendation =>
                existingRecommendation.AdditionalRepairRecommendationId ==
                    recommendationId &&
                existingRecommendation.Booking.CustomerUserId == customerUserId,
                cancellationToken
            );
    }

    // Purpose:
    // Records a customer approval or rejection and reserves required stock atomically when
    // the recommendation is approved.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IRepairRecommendationService abstraction.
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
    // - A Task<RepairRecommendationResult> representing either the successful workflow value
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
    public async Task<RepairRecommendationResult> SubmitCustomerDecisionAsync(
        Guid recommendationId,
        string customerUserId,
        CustomerRepairDecisionRequest request,
        CancellationToken cancellationToken = default
    )
    {
        var decision = request.Decision?.Trim().ToUpperInvariant();

        if (decision is not "APPROVE" and not "REJECT")
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return RepairRecommendationResult.Failed(
                RepairRecommendationFailure.InvalidCustomerDecision
            );
        }

        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var notes = NormalizeOptionalValue(request.Notes);

        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (decision == "REJECT" && string.IsNullOrWhiteSpace(notes))
        {
            // Step: Begin a database transaction so all related state changes succeed or roll
            // back together.
            return RepairRecommendationResult.Failed(
                // Step: Begin a database transaction so all related state changes succeed or
                // roll back together.
                RepairRecommendationFailure.RejectionReasonRequired
            );
        }

        // Step: Begin a database transaction so all related state changes succeed or roll
        // back together.
        await using var databaseTransaction = await _context.Database
            .BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        try
        {
            // Step: Query the required database records using the ownership, status, and
            // relationship filters defined by this workflow.
            var recommendation = await _context.AdditionalRepairRecommendations
                .Include(existingRecommendation => existingRecommendation.Booking)
                    .ThenInclude(booking => booking.Vehicle)
                .Include(existingRecommendation =>
                    existingRecommendation.CreatedByMechanicUser
                )
                .Include(existingRecommendation => existingRecommendation.Items)
                    .ThenInclude(item => item.Part)
                .Include(existingRecommendation => existingRecommendation.Items)
                    .ThenInclude(item => item.PartReservation)
                .FirstOrDefaultAsync(existingRecommendation =>
                    existingRecommendation.AdditionalRepairRecommendationId ==
                        recommendationId &&
                    // Step: Roll back the transaction so a partial workflow change is not
                    // left in the database.
                    existingRecommendation.Booking.CustomerUserId ==
                        // Step: Roll back the transaction so a partial workflow change is not
                        // left in the database.
                        customerUserId,
                    // Step: Roll back the transaction so a partial workflow change is not
                    // left in the database.
                    cancellationToken
                );

            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            if (recommendation is null)
            {
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                await databaseTransaction.RollbackAsync(cancellationToken);

                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return RepairRecommendationResult.Failed(
                    // Step: Roll back the transaction so a partial workflow change is not
                    // left in the database.
                    RepairRecommendationFailure.RecommendationNotFound
                );
            }

            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            if (recommendation.Status !=
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                AdditionalRepairRecommendationStatus.PendingCustomerApproval)
            {
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                await databaseTransaction.RollbackAsync(cancellationToken);

                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return RepairRecommendationResult.Failed(
                    RepairRecommendationFailure.RecommendationAlreadyDecided
                );
            }

            if (decision == "APPROVE")
            {
                var reservationFailure = await ReservePartsForApprovalAsync(
                    // Step: Roll back the transaction so a partial workflow change is not
                    // left in the database.
                    recommendation,
                    // Step: Roll back the transaction so a partial workflow change is not
                    // left in the database.
                    customerUserId,
                    // Step: Roll back the transaction so a partial workflow change is not
                    // left in the database.
                    cancellationToken
                );

                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                if (reservationFailure != RepairRecommendationFailure.None)
                {
                    // Step: Roll back the transaction so a partial workflow change is not
                    // left in the database.
                    await databaseTransaction.RollbackAsync(cancellationToken);

                    // Step: Return a stable service outcome that the caller can translate
                    // without depending on exception text.
                    return RepairRecommendationResult.Failed(
                        reservationFailure
                    );
                }

                // Step: Apply the validated workflow-state change and record the
                // corresponding lifecycle information.
                recommendation.Status =
                    AdditionalRepairRecommendationStatus.Approved;
            }
            else
            {
                // Step: Apply the validated workflow-state change and record the
                // corresponding lifecycle information.
                recommendation.Status =
                    AdditionalRepairRecommendationStatus.Rejected;
            }

            recommendation.CustomerDecisionNotes = notes;
            recommendation.CustomerRespondedAt = DateTimeOffset.UtcNow;
            // Step: Queue a user notification in the current unit of work so it is committed
            // with the related business change.
            recommendation.UpdatedAt = DateTimeOffset.UtcNow;

            // Step: Queue a user notification in the current unit of work so it is committed
            // with the related business change.
            var decisionText = recommendation.Status ==
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                AdditionalRepairRecommendationStatus.Approved
                ? "approved"
                : "rejected";

            // Step: Queue a user notification in the current unit of work so it is committed
            // with the related business change.
            _notificationService.Queue(
                recommendation.CreatedByMechanicUserId,
                NotificationType.RepairRecommendationDecision,
                "Customer repair decision received",
                // Step: Persist the validated entity changes through the current Entity
                // Framework unit of work.
                $"The customer has {decisionText} your additional repair " +
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                $"recommendation for booking " +
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                $"{recommendation.Booking.BookingReference}.",
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                NotificationRelatedEntityType.RepairRecommendation,
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                recommendation.AdditionalRepairRecommendationId
            );

            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            await _context.SaveChangesAsync(cancellationToken);
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            await databaseTransaction.CommitAsync(cancellationToken);

            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            return RepairRecommendationResult.Success(recommendation);
        }
        // Step: Roll back the transaction so a partial workflow change is not left in the
        // database.
        catch (InvalidOperationException)
        {
            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            await databaseTransaction.RollbackAsync(cancellationToken);

            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return RepairRecommendationResult.Failed(
                RepairRecommendationFailure.InventoryReservationUnavailable
            );
        }
    }

    // Purpose:
    // Determines the stable failure reason when a mechanic cannot access a requested booking.
    //
    // Called by:
    // Other methods inside RepairRecommendationService; this helper is not exposed directly
    // to controllers.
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
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous RepairRecommendationFailure value used by the calling controller,
    // background task, or service.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    private async Task<RepairRecommendationFailure>
        GetMechanicBookingAccessFailureAsync(
            Guid bookingId,
            string mechanicUserId,
            CancellationToken cancellationToken
        )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var bookingExists = await _context.ServiceBookings
            .AsNoTracking()
            .AnyAsync(booking => booking.BookingId == bookingId, cancellationToken);

        // Step: Prevent a duplicate record or conflicting assignment before creating or
        // updating application data.
        if (!bookingExists)
        {
            return RepairRecommendationFailure.BookingNotFound;
        }

        var assignedToMechanic = await IsBookingAssignedToMechanicAsync(
            bookingId,
            mechanicUserId,
            cancellationToken
        );

        return assignedToMechanic
            ? RepairRecommendationFailure.None
            : RepairRecommendationFailure.BookingNotAssignedToMechanic;
    }

    // Purpose:
    // Checks whether the requested booking is currently assigned to the specified mechanic.
    //
    // Called by:
    // Other methods inside RepairRecommendationService; this helper is not exposed directly
    // to controllers.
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
    // - An asynchronous bool value used by the calling controller, background task, or
    // service.
    //
    // Expected failure cases:
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    private Task<bool> IsBookingAssignedToMechanicAsync(
        Guid bookingId,
        string mechanicUserId,
        CancellationToken cancellationToken
    )
    {
        return _context.BookingAssignments.AnyAsync(assignment =>
            assignment.BookingId == bookingId &&
            assignment.MechanicUserId == mechanicUserId,
            cancellationToken
        );
    }

    // Purpose:
    // Locks and validates inventory rows, reserves requested quantities, and records
    // reservation transactions for an approved recommendation.
    //
    // Called by:
    // Other methods inside RepairRecommendationService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - recommendation: The recommendation value required by this operation.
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
    // 3. Applies the related inventory movement through the shared transaction service so
    // quantities and audit history remain consistent.
    // 4. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous RepairRecommendationFailure value used by the calling controller,
    // background task, or service.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    private async Task<RepairRecommendationFailure>
        ReservePartsForApprovalAsync(
            AdditionalRepairRecommendation recommendation,
            string customerUserId,
            CancellationToken cancellationToken
        )
    {
        var partItems = recommendation.Items
            .Where(item => item.ItemType == AdditionalRepairItemType.Part)
            .ToList();

        if (partItems.Count == 0)
        {
            return RepairRecommendationFailure.None;
        }

        if (!recommendation.Booking.ServiceCentreId.HasValue)
        {
            return RepairRecommendationFailure.BookingServiceCentreRequired;
        }

        // Step: Confirm that the requested inventory quantity is valid and available before
        // changing stock totals.
        if (partItems.Any(item =>
                !item.PartId.HasValue ||
                !TryGetWholePositiveQuantity(item.Quantity, out _)
            ))
        {
            return RepairRecommendationFailure.InvalidPartReservationData;
        }

        if (partItems.Any(item => item.PartReservation is not null))
        {
            return RepairRecommendationFailure.PartReservationAlreadyExists;
        }

        var requiredQuantitiesByPart = partItems
            .GroupBy(item => item.PartId!.Value)
            .ToDictionary(
                group => group.Key,
                group => group.Sum(item =>
                {
                    TryGetWholePositiveQuantity(item.Quantity, out var quantity);
                    return quantity;
                })
            );

        var requiredPartIds = requiredQuantitiesByPart.Keys.ToList();

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var inventoryItems = await _context.ServiceCentreInventories
            .Include(inventory => inventory.Part)
            .Where(inventory =>
                inventory.ServiceCentreId ==
                    recommendation.Booking.ServiceCentreId.Value &&
                requiredPartIds.Contains(inventory.PartId)
            )
            .ToListAsync(cancellationToken);

        if (inventoryItems.Count != requiredPartIds.Count)
        {
            return RepairRecommendationFailure.PartNotInServiceCentreInventory;
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (inventoryItems.Any(inventory => !inventory.Part.IsActive))
        {
            return RepairRecommendationFailure.PartInactive;
        }

        var inventoryByPartId = inventoryItems.ToDictionary(
            inventory => inventory.PartId
        );

        foreach (var requirement in requiredQuantitiesByPart)
        {
            var inventory = inventoryByPartId[requirement.Key];

            // Step: Confirm that the requested inventory quantity is valid and available
            // before changing stock totals.
            if (inventory.AvailableQuantity < requirement.Value)
            {
                return RepairRecommendationFailure.InsufficientPartStock;
            }
        }

        var now = DateTimeOffset.UtcNow;

        foreach (var item in partItems)
        {
            TryGetWholePositiveQuantity(item.Quantity, out var quantity);

            var inventory = inventoryByPartId[item.PartId!.Value];

            try
            {
                _transactionService.RecordReservation(
                    inventory,
                    quantity,
                    recommendation.BookingId,
                    recommendation.AdditionalRepairRecommendationId,
                    customerUserId,
                    $"Reserved for repair recommendation \"{recommendation.Title}\"."
                );
            }
            catch (InvalidOperationException)
            {
                return RepairRecommendationFailure.InventoryReservationUnavailable;
            }

            var reservation = new AdditionalRepairPartReservation
            {
                RecommendationItem = item,
                ServiceCentreInventory = inventory,
                // Step: Add the new entity to Entity Framework change tracking so it will be
                // inserted during the next save.
                QuantityReserved = quantity,
                // Step: Add the new entity to Entity Framework change tracking so it will be
                // inserted during the next save.
                Status = AdditionalRepairPartReservationStatus.Reserved,
                // Step: Add the new entity to Entity Framework change tracking so it will be
                // inserted during the next save.
                ReservedAt = now,
                // Step: Add the new entity to Entity Framework change tracking so it will be
                // inserted during the next save.
                CreatedAt = now,
                // Step: Add the new entity to Entity Framework change tracking so it will be
                // inserted during the next save.
                UpdatedAt = now
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            };

            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            _context.AdditionalRepairPartReservations.Add(reservation);
        }

        return RepairRecommendationFailure.None;
    }

    // Purpose:
    // Validates recommendation item IDs, quantities, uniqueness, and monetary values before
    // any stock operation begins.
    //
    // Called by:
    // Other methods inside RepairRecommendationService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - items: The items value required by this operation.
    //
    // Process:
    // 1. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A RepairRecommendationFailure used by the calling workflow.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    private static RepairRecommendationFailure ValidateRequestedItems(
        IEnumerable<CreateRepairRecommendationItemRequest> items
    )
    {
        foreach (var item in items)
        {
            if (!Enum.IsDefined(
                    typeof(AdditionalRepairItemType),
                    item.ItemType
                ))
            {
                return RepairRecommendationFailure.InvalidRepairItemType;
            }

            if (item.ItemType == AdditionalRepairItemType.Part)
            {
                if (!item.PartId.HasValue || item.PartId.Value == Guid.Empty)
                {
                    return RepairRecommendationFailure.PartRequired;
                }

                // Step: Confirm that the requested inventory quantity is valid and available
                // before changing stock totals.
                if (!TryGetWholePositiveQuantity(item.Quantity, out _))
                {
                    return RepairRecommendationFailure.PartQuantityMustBeWhole;
                }
            }
            else if (item.PartId.HasValue)
            {
                return RepairRecommendationFailure.PartNotAllowedForItemType;
            }
        }

        return RepairRecommendationFailure.None;
    }

    // Purpose:
    // Builds the reusable detailed recommendation query including booking, customer, vehicle,
    // mechanic, and part data.
    //
    // Called by:
    // Other methods inside RepairRecommendationService; this helper is not exposed directly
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
    // - A IQueryable<AdditionalRepairRecommendation> used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private IQueryable<AdditionalRepairRecommendation> RecommendationDetailsQuery()
    {
        return _context.AdditionalRepairRecommendations
            .AsNoTracking()
            .Include(recommendation => recommendation.Booking)
                .ThenInclude(booking => booking.Vehicle)
            .Include(recommendation => recommendation.CreatedByMechanicUser)
            .Include(recommendation => recommendation.Items)
                .ThenInclude(item => item.Part)
            .Include(recommendation => recommendation.Items)
                .ThenInclude(item => item.PartReservation)
                    .ThenInclude(reservation =>
                        reservation!.ServiceCentreInventory
                    );
    }

    // Purpose:
    // Converts a decimal quantity into a positive whole-number inventory quantity when valid.
    //
    // Called by:
    // Other methods inside RepairRecommendationService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - quantity: The numeric quantity value used by validation or calculation.
    // - wholeQuantity: The numeric whole quantity value used by validation or calculation.
    //
    // Process:
    // 1. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A bool used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private static bool TryGetWholePositiveQuantity(
        decimal quantity,
        out int wholeQuantity
    )
    {
        wholeQuantity = 0;

        if (quantity <= 0 ||
            quantity > int.MaxValue ||
            decimal.Truncate(quantity) != quantity)
        {
            return false;
        }

        wholeQuantity = decimal.ToInt32(quantity);
        return true;
    }

    // Purpose:
    // Trims optional text and converts empty input to null so storage and comparisons remain
    // consistent.
    //
    // Called by:
    // Other methods inside RepairRecommendationService; this helper is not exposed directly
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

    // Purpose:
    // Builds the audit note stored with inventory reservations created from a recommendation
    // approval.
    //
    // Called by:
    // Other methods inside RepairRecommendationService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - baseNote: The base note value required by this operation.
    // - additionalNotes: The additional notes value required by this operation.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A string used by the calling workflow.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    private static string BuildReservationNote(
        string baseNote,
        string? additionalNotes
    )
    {
        return string.IsNullOrWhiteSpace(additionalNotes)
            ? baseNote
            : $"{baseNote} Notes: {additionalNotes}";
    }
}
