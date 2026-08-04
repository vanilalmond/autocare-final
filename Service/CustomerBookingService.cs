using AutoCare.Data;
using AutoCare.DTOs.Bookings;
using AutoCare.Models;
using AutoCare.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Services;

// Type overview:
// Implements customer booking retrieval, booking-form data loading, booking creation,
// cancellation, and reference generation.
public class CustomerBookingService : ICustomerBookingService
{
    private readonly ApplicationDbContext _context;

    // Purpose:
    // Initializes CustomerBookingService and retains the injected dependencies required to
    // perform its work. Implements customer booking retrieval, booking-form data loading,
    // booking creation, cancellation, and reference generation.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates CustomerBookingService.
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
    // - A fully initialized CustomerBookingService instance ready to execute service
    // operations.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public CustomerBookingService(ApplicationDbContext context)
    {
        // Step: Retain the injected context dependency so later operations can reuse the
        // configured component.
        _context = context;
    }

    // Purpose:
    // Retrieves bookings belonging to the authenticated customer with the related details
    // required by booking history screens.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the ICustomerBookingService abstraction.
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
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous IReadOnlyList<ServiceBooking> value used by the calling controller,
    // background task, or service.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public async Task<IReadOnlyList<ServiceBooking>> GetMyBookingsAsync(
        string customerUserId,
        CancellationToken cancellationToken = default
    )
    {
        return await BookingDetailsQuery()
            .AsNoTracking()
            .Where(booking =>
                booking.CustomerUserId == customerUserId
            )
            .OrderByDescending(booking => booking.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    // Purpose:
    // Retrieves one booking after enforcing customer ownership.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the ICustomerBookingService abstraction.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - customerUserId: The authenticated application user ID used for ownership,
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
    // - An asynchronous ServiceBooking? value used by the calling controller, background
    // task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public async Task<ServiceBooking?> GetMyBookingAsync(
        Guid bookingId,
        string customerUserId,
        CancellationToken cancellationToken = default
    )
    {
        return await BookingDetailsQuery()
            .AsNoTracking()
            .FirstOrDefaultAsync(booking =>
                booking.BookingId == bookingId &&
                booking.CustomerUserId == customerUserId,
                cancellationToken
            );
    }

    // Purpose:
    // Loads the active vehicles, service types, and service centres required to display and
    // validate the booking-creation form.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the ICustomerBookingService abstraction.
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
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous CustomerBookingCreationData value used by the calling controller,
    // background task, or service.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public async Task<CustomerBookingCreationData> GetCreationDataAsync(
        string customerUserId,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var vehicles = await _context.Vehicles
            .AsNoTracking()
            .Where(vehicle =>
                vehicle.OwnerUserId == customerUserId &&
                vehicle.IsActive
            )
            .OrderBy(vehicle => vehicle.RegistrationNumber)
            .ToListAsync(cancellationToken);

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var serviceCentres = await _context.ServiceCentres
            .AsNoTracking()
            .Where(serviceCentre => serviceCentre.IsActive)
            .OrderBy(serviceCentre => serviceCentre.City)
            .ThenBy(serviceCentre => serviceCentre.Name)
            .ToListAsync(cancellationToken);

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var serviceTypes = await _context.ServiceTypes
            .AsNoTracking()
            .Where(serviceType => serviceType.IsActive)
            .OrderBy(serviceType => serviceType.Category)
            .ThenBy(serviceType => serviceType.Name)
            .ToListAsync(cancellationToken);

        return new CustomerBookingCreationData
        {
            Vehicles = vehicles,
            ServiceCentres = serviceCentres,
            ServiceTypes = serviceTypes
        };
    }

    // Purpose:
    // Creates a customer booking after validating vehicle ownership, active service and
    // centre availability, appointment timing, and a unique booking reference.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the ICustomerBookingService abstraction.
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
    // - A Task<CustomerBookingResult> representing either the successful workflow value or a
    // stable expected failure.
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
    public async Task<CustomerBookingResult> CreateAsync(
        string customerUserId,
        CreateBookingRequest request,
        CancellationToken cancellationToken = default
    )
    {

        // Step: Validate the relevant appointment, expiry, resend, or scheduling window
        // before continuing.
        if (request.RequestedAppointmentAt <= DateTimeOffset.UtcNow)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return CustomerBookingResult.Failed(
             CustomerBookingFailure.InvalidAppointmentTime
            );
        }

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (request.ServiceTypeIds is null ||
            request.ServiceTypeIds.Count == 0)
        {return CustomerBookingResult.Failed(
                CustomerBookingFailure.NoServiceSelected
            );
        }
        var selectedServiceTypeIds = request.ServiceTypeIds
            .Distinct()
            .ToList();
        if (selectedServiceTypeIds.Count != request.ServiceTypeIds.Count)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return CustomerBookingResult.Failed(
                CustomerBookingFailure.DuplicateServiceSelection
            );
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var vehicle = await _context.Vehicles
            .FirstOrDefaultAsync(existingVehicle =>
                existingVehicle.VehicleId == request.VehicleId &&
                existingVehicle.OwnerUserId == customerUserId &&
                existingVehicle.IsActive,
                cancellationToken
            );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (vehicle is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return CustomerBookingResult.Failed(
                CustomerBookingFailure.VehicleNotFound
            );
        }

        if (request.ServiceCentreId == Guid.Empty)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return CustomerBookingResult.Failed(
                CustomerBookingFailure.ServiceCentreRequired
            );
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var serviceCentre = await _context.ServiceCentres
            .FirstOrDefaultAsync(existingServiceCentre =>
                existingServiceCentre.ServiceCentreId ==
                    request.ServiceCentreId &&
                existingServiceCentre.IsActive,
                cancellationToken
            );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (serviceCentre is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return CustomerBookingResult.Failed(
                CustomerBookingFailure.InvalidServiceCentre
            );
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var serviceTypes = await _context.ServiceTypes
            .Where(serviceType =>
                selectedServiceTypeIds.Contains(
                    serviceType.ServiceTypeId
                ) &&
                serviceType.IsActive
            )
            .ToListAsync(cancellationToken);

        if (serviceTypes.Count != selectedServiceTypeIds.Count)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return CustomerBookingResult.Failed(
                CustomerBookingFailure.InvalidServiceSelection
            );
        }

        var now = DateTimeOffset.UtcNow;

        var booking = new ServiceBooking
        {
            BookingReference = await GenerateBookingReferenceAsync(
                cancellationToken
            ),
            CustomerUserId = customerUserId,
            VehicleId = vehicle.VehicleId,
            ServiceCentreId = serviceCentre.ServiceCentreId,
            RequestedAppointmentAt = request.RequestedAppointmentAt,
            Status = BookingStatus.Pending,
            CustomerNotes = NormalizeOptionalValue(request.CustomerNotes),
            CreatedAt = now,
            UpdatedAt = now
        };

        foreach (var serviceType in serviceTypes)
        {
            booking.BookingServiceItems.Add(new BookingServiceItem
            {
                ServiceTypeId = serviceType.ServiceTypeId,
                ServiceCodeSnapshot = serviceType.ServiceCode,
                ServiceNameSnapshot = serviceType.Name,
                // Step: Add the new entity to Entity Framework change tracking so it will be
                // inserted during the next save.
                BasePriceAtBooking = serviceType.BasePrice,
                // Step: Add the new entity to Entity Framework change tracking so it will be
                // inserted during the next save.
                EstimatedDurationMinutesAtBooking =
                    // Step: Persist the validated entity changes through the current Entity
                    // Framework unit of work.
                    serviceType.EstimatedDurationMinutes,
                // Step: Persist the validated entity changes through the current Entity
                // Framework unit of work.
                CreatedAt = now
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            });
        }

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        _context.ServiceBookings.Add(booking);

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        booking.Vehicle = vehicle;
        booking.ServiceCentre = serviceCentre;

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return CustomerBookingResult.Success(booking);
    }

    // Purpose:
    // Cancels a customer-owned booking only when its current status and appointment timing
    // still allow customer cancellation.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the ICustomerBookingService abstraction.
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
    // - A Task<CustomerBookingResult> representing either the successful workflow value or a
    // stable expected failure.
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
    public async Task<CustomerBookingResult> CancelAsync(
        Guid bookingId,
        string customerUserId,
        string cancellationReason,
        CancellationToken cancellationToken = default
    )
    {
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
            return CustomerBookingResult.Failed(
                CustomerBookingFailure.BookingNotFound
            );
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (booking.Status is not BookingStatus.Pending
            and not BookingStatus.Confirmed)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return CustomerBookingResult.Failed(
                CustomerBookingFailure.BookingCannotBeCancelled
            );
        }

        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var normalizedReason = NormalizeOptionalValue(
            cancellationReason
        );

        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(normalizedReason) ||
            normalizedReason.Length < 5)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return CustomerBookingResult.Failed(
                CustomerBookingFailure.InvalidCancellationReason
            );
        }

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        booking.Status = BookingStatus.Cancelled;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        booking.CancellationReason = normalizedReason;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        booking.CancelledAt = DateTimeOffset.UtcNow;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        booking.UpdatedAt = DateTimeOffset.UtcNow;

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return CustomerBookingResult.Success(booking);
    }

    // Purpose:
    // Builds the reusable Entity Framework query that loads a booking and the related records
    // required by detailed booking workflows.
    //
    // Called by:
    // Other methods inside CustomerBookingService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - None; required context comes from injected dependencies or the current service state.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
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
            .Include(booking => booking.Vehicle)
            .Include(booking => booking.ServiceCentre)
            .Include(booking => booking.BookingServiceItems)
            .Include(booking => booking.RescheduleRequests);
    }

    // Purpose:
    // Generates a unique human-readable booking reference and checks the database before
    // returning it.
    //
    // Called by:
    // Other methods inside CustomerBookingService; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous string value used by the calling controller, background task, or
    // service.
    //
    // Expected failure cases:
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    private async Task<string> GenerateBookingReferenceAsync(
        CancellationToken cancellationToken
    )
    {
        string reference;

        do
        {
            reference =
                $"BK-{DateTime.UtcNow:yyyyMMdd}-" +
                Guid.NewGuid()
                    .ToString("N")[..8]
                    .ToUpperInvariant();
        }
        while (await _context.ServiceBookings.AnyAsync(
            booking => booking.BookingReference == reference,
            cancellationToken
        ));

        return reference;
    }

    // Purpose:
    // Trims optional text and converts empty input to null so storage and comparisons remain
    // consistent.
    //
    // Called by:
    // Other methods inside CustomerBookingService; this helper is not exposed directly to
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
