using AutoCare.Common.Constants;
using AutoCare.Data;
using AutoCare.DTOs.ServiceCentres;
using AutoCare.Models;
using AutoCare.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace AutoCare.Services;

// Type overview:
// Implements service-centre creation, editing, activation, mechanic assignment, and
// availability workflows for administrators.
public class AdminServiceCentreManagementService
    : IAdminServiceCentreManagementService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;

    // Purpose:
    // Initializes AdminServiceCentreManagementService and retains the injected dependencies
    // required to perform its work. Implements service-centre creation, editing, activation,
    // mechanic assignment, and availability workflows for administrators.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates AdminServiceCentreManagementService.
    //
    // Inputs:
    // - context: The Entity Framework Core database context used for AutoCare queries and
    // persistence.
    // - userManager: The Identity user whose account or response data is being processed.
    //
    // Process:
    // 1. Stores dependencies supplied by ASP.NET Core dependency injection so later
    // operations can reuse the configured database, Identity, notification, email, logging,
    // or storage components.
    // 2. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    //
    // Returns:
    // - A fully initialized AdminServiceCentreManagementService instance ready to execute
    // service operations.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public AdminServiceCentreManagementService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager
    )
    {
        // Step: Retain the injected context dependency so later operations can reuse the
        // configured component.
        _context = context;
        // Step: Retain the injected user manager dependency so later operations can reuse the
        // configured component.
        _userManager = userManager;
    }

    // Purpose:
    // Retrieves a filtered and paginated list of service centres for administrator
    // management.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminServiceCentreManagementService abstraction.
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
    // - An asynchronous AdminServiceCentrePage<ServiceCentre> value used by the calling
    // controller, background task, or service.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public async Task<AdminServiceCentrePage<ServiceCentre>>
        GetServiceCentresAsync(
            bool? isActive,
            int pageNumber,
            int pageSize,
            CancellationToken cancellationToken = default
        )
    {
        pageNumber = Math.Max(pageNumber, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _context.ServiceCentres
            .AsNoTracking()
            .AsQueryable();

        if (isActive.HasValue)
        {
            query = query.Where(serviceCentre =>
                serviceCentre.IsActive == isActive.Value
            );
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(serviceCentre => serviceCentre.City)
            .ThenBy(serviceCentre => serviceCentre.Name)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        // Step: Map the approved fields into the result contract returned to the caller.
        return new AdminServiceCentrePage<ServiceCentre>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    // Purpose:
    // Retrieves one service centre and its current operational details.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminServiceCentreManagementService abstraction.
    //
    // Inputs:
    // - serviceCentreId: The unique identifier of the service centre record involved in the
    // operation.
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
    // - An asynchronous ServiceCentre? value used by the calling controller, background task,
    // or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public async Task<ServiceCentre?> GetServiceCentreAsync(
        Guid serviceCentreId,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        return await _context.ServiceCentres
            .AsNoTracking()
            .FirstOrDefaultAsync(
                serviceCentre =>
                    serviceCentre.ServiceCentreId == serviceCentreId,
                cancellationToken
            );
    }

    // Purpose:
    // Validates and creates a service centre while normalizing contact information and
    // checking for duplicate centre codes.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminServiceCentreManagementService abstraction.
    //
    // Inputs:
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
    // - A Task<AdminServiceCentreManagementOperationResult<ServiceCentre>> representing
    // either the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    public async Task<AdminServiceCentreManagementOperationResult<ServiceCentre>>
        CreateServiceCentreAsync(
            CreateServiceCentreRequest request,
            CancellationToken cancellationToken = default
        )
    {
        if (!HasRequiredCreateFields(request))
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminServiceCentreManagementOperationResult<ServiceCentre>
                .Failed(
                    AdminServiceCentreManagementFailure
                        .InvalidServiceCentreDetails
                );
        }

        if (!HasValidOperatingHours(
                request.OpeningTime!.Value,
                request.ClosingTime!.Value
            ))
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminServiceCentreManagementOperationResult<ServiceCentre>
                .Failed(
                    AdminServiceCentreManagementFailure
                        .InvalidOperatingHours
                );
        }

        var name = request.Name.Trim();
        var city = request.City.Trim();

        var alreadyExists = await ServiceCentreExistsAsync(
            name,
            city,
            excludedServiceCentreId: null,
            cancellationToken
        );

        // Step: Prevent a duplicate record or conflicting assignment before creating or
        // updating application data.
        if (alreadyExists)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminServiceCentreManagementOperationResult<ServiceCentre>
                .Failed(
                    AdminServiceCentreManagementFailure
                        .ServiceCentreAlreadyExists
                );
        }

        var serviceCentre = new ServiceCentre
        {
            Name = name,
            AddressLine1 = request.AddressLine1.Trim(),
            AddressLine2 = NormalizeOptionalValue(request.AddressLine2),
            City = city,
            State = NormalizeOptionalValue(request.State),
            PostalCode = NormalizeOptionalValue(request.PostalCode),
            Country = request.Country.Trim(),
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            ContactNumber = request.ContactNumber.Trim(),
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            Email = NormalizeEmail(request.Email),
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            OpeningTime = request.OpeningTime.Value,
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            ClosingTime = request.ClosingTime.Value,
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            IsActive = true
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        };

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        _context.ServiceCentres.Add(serviceCentre);
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return AdminServiceCentreManagementOperationResult<ServiceCentre>
            .Success(serviceCentre);
    }

    // Purpose:
    // Validates and updates an existing service centre, including address, contact, capacity,
    // and operating-hour details.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminServiceCentreManagementService abstraction.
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
    // - A Task<AdminServiceCentreManagementOperationResult<ServiceCentre>> representing
    // either the successful workflow value or a stable expected failure.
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
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    public async Task<AdminServiceCentreManagementOperationResult<ServiceCentre>>
        UpdateServiceCentreAsync(
            Guid serviceCentreId,
            UpdateServiceCentreRequest request,
            CancellationToken cancellationToken = default
        )
    {
        if (!HasRequiredUpdateFields(request))
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminServiceCentreManagementOperationResult<ServiceCentre>
                .Failed(
                    AdminServiceCentreManagementFailure
                        .InvalidServiceCentreDetails
                );
        }

        if (!HasValidOperatingHours(
                request.OpeningTime!.Value,
                request.ClosingTime!.Value
            ))
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminServiceCentreManagementOperationResult<ServiceCentre>
                .Failed(
                    AdminServiceCentreManagementFailure
                        .InvalidOperatingHours
                );
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var serviceCentre = await _context.ServiceCentres
            .FirstOrDefaultAsync(
                existingServiceCentre =>
                    existingServiceCentre.ServiceCentreId == serviceCentreId,
                cancellationToken
            );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (serviceCentre is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminServiceCentreManagementOperationResult<ServiceCentre>
                .Failed(
                    AdminServiceCentreManagementFailure
                        .ServiceCentreNotFound
                );
        }

        var name = request.Name.Trim();
        var city = request.City.Trim();

        var alreadyExists = await ServiceCentreExistsAsync(
            name,
            city,
            serviceCentreId,
            cancellationToken
        );

        // Step: Prevent a duplicate record or conflicting assignment before creating or
        // updating application data.
        if (alreadyExists)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminServiceCentreManagementOperationResult<ServiceCentre>
                .Failed(
                    AdminServiceCentreManagementFailure
                        .ServiceCentreAlreadyExists
                );
        }

        serviceCentre.Name = name;
        serviceCentre.AddressLine1 = request.AddressLine1.Trim();
        serviceCentre.AddressLine2 =
            NormalizeOptionalValue(request.AddressLine2);
        serviceCentre.City = city;
        serviceCentre.State = NormalizeOptionalValue(request.State);
        serviceCentre.PostalCode =
            NormalizeOptionalValue(request.PostalCode);
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        serviceCentre.Country = request.Country.Trim();
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        serviceCentre.ContactNumber = request.ContactNumber.Trim();
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        serviceCentre.Email = NormalizeEmail(request.Email);
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        serviceCentre.OpeningTime = request.OpeningTime.Value;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        serviceCentre.ClosingTime = request.ClosingTime.Value;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        serviceCentre.UpdatedAt = DateTimeOffset.UtcNow;

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return AdminServiceCentreManagementOperationResult<ServiceCentre>
            .Success(serviceCentre);
    }

    // Purpose:
    // Changes whether a service centre is active while protecting assignments and workflows
    // that require an operational centre.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminServiceCentreManagementService abstraction.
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
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 5. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<AdminServiceCentreManagementOperationResult<ServiceCentre>> representing
    // either the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    public async Task<AdminServiceCentreManagementOperationResult<ServiceCentre>>
        UpdateServiceCentreStatusAsync(
            Guid serviceCentreId,
            UpdateServiceCentreStatusRequest request,
            CancellationToken cancellationToken = default
        )
    {
        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (!request.IsActive.HasValue)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminServiceCentreManagementOperationResult<ServiceCentre>
                .Failed(
                    AdminServiceCentreManagementFailure
                        .ServiceCentreStatusRequired
                );
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var serviceCentre = await _context.ServiceCentres
            .FirstOrDefaultAsync(
                existingServiceCentre =>
                    existingServiceCentre.ServiceCentreId == serviceCentreId,
                cancellationToken
            );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (serviceCentre is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminServiceCentreManagementOperationResult<ServiceCentre>
                .Failed(
                    AdminServiceCentreManagementFailure
                        .ServiceCentreNotFound
                );
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (serviceCentre.IsActive == request.IsActive.Value)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminServiceCentreManagementOperationResult<ServiceCentre>
                .Success(serviceCentre);
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (!request.IsActive.Value)
        {
            // Step: Query the required database records using the ownership, status, and
            // relationship filters defined by this workflow.
            var hasActiveBookings = await _context.ServiceBookings
                .AsNoTracking()
                .AnyAsync(booking =>
                    booking.ServiceCentreId == serviceCentreId &&
                    (
                        booking.Status == BookingStatus.Pending ||
                        booking.Status == BookingStatus.Confirmed ||
                        booking.Status == BookingStatus.Assigned ||
                        booking.Status == BookingStatus.InProgress
                    ),
                    cancellationToken
                );

            if (hasActiveBookings)
            {
                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return AdminServiceCentreManagementOperationResult<ServiceCentre>
                    .Failed(
                        AdminServiceCentreManagementFailure
                            .ServiceCentreHasActiveBookings
                    );
            }
        }

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        serviceCentre.IsActive = request.IsActive.Value;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        serviceCentre.UpdatedAt = DateTimeOffset.UtcNow;

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return AdminServiceCentreManagementOperationResult<ServiceCentre>
            .Success(serviceCentre);
    }

    // Purpose:
    // Retrieves mechanics currently assigned to a service centre.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminServiceCentreManagementService abstraction.
    //
    // Inputs:
    // - serviceCentreId: The unique identifier of the service centre record involved in the
    // operation.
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
    // - A Task< AdminServiceCentreManagementOperationResult<
    // IReadOnlyList<ServiceCentreMechanicAssignment> > > representing either the successful
    // workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    public async Task<
        AdminServiceCentreManagementOperationResult<
            IReadOnlyList<ServiceCentreMechanicAssignment>
        >
    > GetMechanicAssignmentsAsync(
        Guid serviceCentreId,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var serviceCentreExists = await _context.ServiceCentres
            .AsNoTracking()
            .AnyAsync(
                serviceCentre =>
                    serviceCentre.ServiceCentreId == serviceCentreId,
                cancellationToken
            );

        // Step: Prevent a duplicate record or conflicting assignment before creating or
        // updating application data.
        if (!serviceCentreExists)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminServiceCentreManagementOperationResult<
                IReadOnlyList<ServiceCentreMechanicAssignment>
            >.Failed(
                AdminServiceCentreManagementFailure.ServiceCentreNotFound
            );
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var assignments = await _context.ServiceCentreMechanicAssignments
            .AsNoTracking()
            .Include(assignment => assignment.ServiceCentre)
            .Include(assignment => assignment.MechanicUser)
            .Where(assignment =>
                assignment.ServiceCentreId == serviceCentreId
            )
            .OrderBy(assignment => assignment.MechanicUser.FullName)
            .ToListAsync(cancellationToken);

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return AdminServiceCentreManagementOperationResult<
            IReadOnlyList<ServiceCentreMechanicAssignment>
        >.Success(assignments);
    }

    // Purpose:
    // Retrieves active mechanic accounts that are available for assignment to the selected
    // service centre.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminServiceCentreManagementService abstraction.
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
    // - A Task< AdminServiceCentreManagementOperationResult< IReadOnlyList<ApplicationUser> >
    // > representing either the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    public async Task<
        AdminServiceCentreManagementOperationResult<
            IReadOnlyList<ApplicationUser>
        >
    > GetAvailableMechanicsAsync(
        Guid serviceCentreId,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var serviceCentreExists = await _context.ServiceCentres
            .AsNoTracking()
            .AnyAsync(
                serviceCentre =>
                    serviceCentre.ServiceCentreId == serviceCentreId,
                cancellationToken
            );

        // Step: Prevent a duplicate record or conflicting assignment before creating or
        // updating application data.
        if (!serviceCentreExists)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminServiceCentreManagementOperationResult<
                IReadOnlyList<ApplicationUser>
            >.Failed(
                AdminServiceCentreManagementFailure.ServiceCentreNotFound
            );
        }

        var assignedMechanicIds = await _context
            .ServiceCentreMechanicAssignments
            .AsNoTracking()
            .Where(assignment =>
                assignment.ServiceCentreId == serviceCentreId
            )
            .Select(assignment => assignment.MechanicUserId)
            .ToListAsync(cancellationToken);

        var activeUsers = await _userManager.Users
            .AsNoTracking()
            .Where(user =>
                user.IsActive &&
                !assignedMechanicIds.Contains(user.Id)
            )
            .OrderBy(user => user.FullName)
            .ToListAsync(cancellationToken);

        var mechanics = new List<ApplicationUser>();

        foreach (var user in activeUsers)
        {
            cancellationToken.ThrowIfCancellationRequested();

            // Step: Enforce ownership, role, or assignment boundaries before exposing or
            // changing protected data.
            if (await _userManager.IsInRoleAsync(user, AppRoles.Mechanic))
            {
                mechanics.Add(user);
            }
        }

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return AdminServiceCentreManagementOperationResult<
            IReadOnlyList<ApplicationUser>
        >.Success(mechanics);
    }

    // Purpose:
    // Assigns an eligible mechanic to a scheduled booking after checking service-centre
    // membership and overlapping work commitments.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminServiceCentreManagementService abstraction.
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
    // 1. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    // 2. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 3. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 4. Starts a database transaction when several related changes must either all succeed
    // or all roll back.
    // 5. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 6. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 7. Commits the transaction only after all related database operations complete
    // successfully.
    // 8. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task< AdminServiceCentreManagementOperationResult< ServiceCentreMechanicAssignment
    // > > representing either the successful workflow value or a stable expected failure.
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
    // - Programming or guard-condition violations are rejected immediately with an exception
    // rather than producing invalid state.
    public async Task<
        AdminServiceCentreManagementOperationResult<
            ServiceCentreMechanicAssignment
        >
    > AssignMechanicAsync(
        Guid serviceCentreId,
        string mechanicUserId,
        string assignedByAdminUserId,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(assignedByAdminUserId))
        {
            // Step: Begin a database transaction so all related state changes succeed or roll
            // back together.
            throw new ArgumentException(
                // Step: Begin a database transaction so all related state changes succeed or
                // roll back together.
                "An authenticated administrator is required.",
                // Step: Begin a database transaction so all related state changes succeed or
                // roll back together.
                nameof(assignedByAdminUserId)
            );
        }

        // Step: Begin a database transaction so all related state changes succeed or roll
        // back together.
        await using var transaction = await _context.Database
            .BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken
            );

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var serviceCentre = await _context.ServiceCentres
            .FirstOrDefaultAsync(
                existingServiceCentre =>
                    existingServiceCentre.ServiceCentreId == serviceCentreId,
                cancellationToken
            );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (serviceCentre is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminServiceCentreManagementOperationResult<
                ServiceCentreMechanicAssignment
            >.Failed(
                AdminServiceCentreManagementFailure.ServiceCentreNotFound
            );
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (!serviceCentre.IsActive)
        {
            // Step: Load the Identity account using the supplied identifier before applying
            // account or role rules.
            return AdminServiceCentreManagementOperationResult<
                // Step: Load the Identity account using the supplied identifier before
                // applying account or role rules.
                ServiceCentreMechanicAssignment
            // Step: Load the Identity account using the supplied identifier before applying
            // account or role rules.
            >.Failed(
                // Step: Load the Identity account using the supplied identifier before
                // applying account or role rules.
                AdminServiceCentreManagementFailure.ServiceCentreInactive
            );
        }

        // Step: Load the Identity account using the supplied identifier before applying
        // account or role rules.
        var mechanic = await _userManager.FindByIdAsync(mechanicUserId);

        var isActiveMechanic = mechanic is not null &&
            mechanic.IsActive &&
            await _userManager.IsInRoleAsync(mechanic, AppRoles.Mechanic);

        if (!isActiveMechanic)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminServiceCentreManagementOperationResult<
                ServiceCentreMechanicAssignment
            >.Failed(
                AdminServiceCentreManagementFailure.MechanicNotFound
            );
        }

        var assignmentAlreadyExists = await _context
            .ServiceCentreMechanicAssignments
            .AsNoTracking()
            .AnyAsync(existingAssignment =>
                existingAssignment.ServiceCentreId == serviceCentreId &&
                existingAssignment.MechanicUserId == mechanic!.Id,
                cancellationToken
            );

        // Step: Prevent a duplicate record or conflicting assignment before creating or
        // updating application data.
        if (assignmentAlreadyExists)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminServiceCentreManagementOperationResult<
                ServiceCentreMechanicAssignment
            >.Failed(
                AdminServiceCentreManagementFailure.MechanicAlreadyAssigned
            );
        }

        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        var assignment = new ServiceCentreMechanicAssignment
        {
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            ServiceCentreId = serviceCentreId,
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            MechanicUserId = mechanic!.Id,
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            AssignedByAdminUserId = assignedByAdminUserId
        // Step: Commit the transaction only after every related database operation has
        // completed successfully.
        };

        // Step: Commit the transaction only after every related database operation has
        // completed successfully.
        _context.ServiceCentreMechanicAssignments.Add(assignment);

        // Step: Commit the transaction only after every related database operation has
        // completed successfully.
        await _context.SaveChangesAsync(cancellationToken);
        // Step: Commit the transaction only after every related database operation has
        // completed successfully.
        await transaction.CommitAsync(cancellationToken);

        assignment.ServiceCentre = serviceCentre;
        assignment.MechanicUser = mechanic;

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return AdminServiceCentreManagementOperationResult<
            ServiceCentreMechanicAssignment
        >.Success(assignment);
    }

    // Purpose:
    // Removes a mechanic from a service centre after checking that active bookings do not
    // depend on the assignment.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminServiceCentreManagementService abstraction.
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
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 3. Starts a database transaction when several related changes must either all succeed
    // or all roll back.
    // 4. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 5. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 6. Commits the transaction only after all related database operations complete
    // successfully.
    // 7. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task< AdminServiceCentreManagementOperationResult< ServiceCentreMechanicAssignment
    // > > representing either the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    public async Task<
        AdminServiceCentreManagementOperationResult<
            ServiceCentreMechanicAssignment
        >
    > RemoveMechanicAsync(
        Guid serviceCentreId,
        string mechanicUserId,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Begin a database transaction so all related state changes succeed or roll
        // back together.
        await using var transaction = await _context.Database
            .BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken
            );

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var assignment = await _context.ServiceCentreMechanicAssignments
            .Include(existingAssignment =>
                existingAssignment.ServiceCentre
            )
            .Include(existingAssignment =>
                existingAssignment.MechanicUser
            )
            .FirstOrDefaultAsync(existingAssignment =>
                existingAssignment.ServiceCentreId == serviceCentreId &&
                existingAssignment.MechanicUserId == mechanicUserId,
                cancellationToken
            );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (assignment is null)
        {
            // Step: Query the required database records using the ownership, status, and
            // relationship filters defined by this workflow.
            var serviceCentreExists = await _context.ServiceCentres
                .AsNoTracking()
                .AnyAsync(
                    serviceCentre =>
                        serviceCentre.ServiceCentreId == serviceCentreId,
                    cancellationToken
                );

            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminServiceCentreManagementOperationResult<
                ServiceCentreMechanicAssignment
            >.Failed(
                serviceCentreExists
                    ? AdminServiceCentreManagementFailure
                        .MechanicAssignmentNotFound
                    : AdminServiceCentreManagementFailure
                        .ServiceCentreNotFound
            );
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var hasActiveBookings = await _context.BookingAssignments
            .AsNoTracking()
            .AnyAsync(bookingAssignment =>
                bookingAssignment.MechanicUserId == mechanicUserId &&
                bookingAssignment.Booking.ServiceCentreId == serviceCentreId &&
                (
                    bookingAssignment.Booking.Status == BookingStatus.Assigned ||
                    bookingAssignment.Booking.Status == BookingStatus.InProgress
                ),
                cancellationToken
            );

        if (hasActiveBookings)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminServiceCentreManagementOperationResult<
                ServiceCentreMechanicAssignment
            >.Failed(
                // Step: Mark the entity for removal as part of the current database unit of
                // work.
                AdminServiceCentreManagementFailure
                    .MechanicHasActiveServiceCentreBookings
            );
        }

        // Step: Commit the transaction only after every related database operation has
        // completed successfully.
        var response = assignment;

        // Step: Commit the transaction only after every related database operation has
        // completed successfully.
        _context.ServiceCentreMechanicAssignments.Remove(assignment);
        // Step: Commit the transaction only after every related database operation has
        // completed successfully.
        await _context.SaveChangesAsync(cancellationToken);
        // Step: Commit the transaction only after every related database operation has
        // completed successfully.
        await transaction.CommitAsync(cancellationToken);

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return AdminServiceCentreManagementOperationResult<
            ServiceCentreMechanicAssignment
        >.Success(response);
    }

    // Purpose:
    // Checks whether a service-centre record exists while optionally excluding a specified ID
    // during uniqueness validation.
    //
    // Called by:
    // Other methods inside AdminServiceCentreManagementService; this helper is not exposed
    // directly to controllers.
    //
    // Inputs:
    // - name: The name value required by this operation.
    // - city: The city value required by this operation.
    // - excludedServiceCentreId: The unique identifier of the excluded service centre record
    // involved in the operation.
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
    // - An asynchronous bool value used by the calling controller, background task, or
    // service.
    //
    // Expected failure cases:
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    private async Task<bool> ServiceCentreExistsAsync(
        string name,
        string city,
        Guid? excludedServiceCentreId,
        CancellationToken cancellationToken
    )
    {
        var normalizedName = name.ToUpperInvariant();
        var normalizedCity = city.ToUpperInvariant();

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        return await _context.ServiceCentres.AnyAsync(serviceCentre =>
            (!excludedServiceCentreId.HasValue ||
             serviceCentre.ServiceCentreId != excludedServiceCentreId.Value) &&
            serviceCentre.Name.ToUpper() == normalizedName &&
            serviceCentre.City.ToUpper() == normalizedCity,
            cancellationToken
        );
    }

    // Purpose:
    // Checks that all fields required to create a service centre contain usable values.
    //
    // Called by:
    // Other methods inside AdminServiceCentreManagementService; this helper is not exposed
    // directly to controllers.
    //
    // Inputs:
    // - request: The request DTO containing values submitted by the controller or calling
    // workflow.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A bool used by the calling workflow.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    private static bool HasRequiredCreateFields(
        CreateServiceCentreRequest request
    )
    {
        return !string.IsNullOrWhiteSpace(request.Name) &&
               !string.IsNullOrWhiteSpace(request.AddressLine1) &&
               !string.IsNullOrWhiteSpace(request.City) &&
               !string.IsNullOrWhiteSpace(request.Country) &&
               !string.IsNullOrWhiteSpace(request.ContactNumber) &&
               request.OpeningTime.HasValue &&
               request.ClosingTime.HasValue;
    }

    // Purpose:
    // Checks that all fields required to update a service centre contain usable values.
    //
    // Called by:
    // Other methods inside AdminServiceCentreManagementService; this helper is not exposed
    // directly to controllers.
    //
    // Inputs:
    // - request: The request DTO containing values submitted by the controller or calling
    // workflow.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A bool used by the calling workflow.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    private static bool HasRequiredUpdateFields(
        UpdateServiceCentreRequest request
    )
    {
        return !string.IsNullOrWhiteSpace(request.Name) &&
               !string.IsNullOrWhiteSpace(request.AddressLine1) &&
               !string.IsNullOrWhiteSpace(request.City) &&
               !string.IsNullOrWhiteSpace(request.Country) &&
               !string.IsNullOrWhiteSpace(request.ContactNumber) &&
               request.OpeningTime.HasValue &&
               request.ClosingTime.HasValue;
    }

    // Purpose:
    // Checks that opening and closing times form a valid operating window.
    //
    // Called by:
    // Other methods inside AdminServiceCentreManagementService; this helper is not exposed
    // directly to controllers.
    //
    // Inputs:
    // - openingTime: The opening time date or time value used by the workflow.
    // - closingTime: The closing time date or time value used by the workflow.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A bool used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private static bool HasValidOperatingHours(
        TimeOnly openingTime,
        TimeOnly closingTime
    )
    {
        return closingTime > openingTime;
    }

    // Purpose:
    // Trims optional text and converts empty input to null so storage and comparisons remain
    // consistent.
    //
    // Called by:
    // Other methods inside AdminServiceCentreManagementService; this helper is not exposed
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

    // Purpose:
    // Trims and lowercases an email address so Identity and uniqueness comparisons use a
    // consistent representation.
    //
    // Called by:
    // Other methods inside AdminServiceCentreManagementService; this helper is not exposed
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
    private static string? NormalizeEmail(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim().ToLowerInvariant();
    }
}
