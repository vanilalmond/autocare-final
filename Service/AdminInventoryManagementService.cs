using AutoCare.Data;
using AutoCare.DTOs.Inventory;
using AutoCare.DTOs.Parts;
using AutoCare.Models;
using AutoCare.Models.Enums;
using Microsoft.EntityFrameworkCore;
using System.Data;

namespace AutoCare.Services;

// Type overview:
// Implements administrator catalogue and inventory workflows for parts, service-centre stock,
// stock movements, adjustments, and transaction history.
public class AdminInventoryManagementService
    : IAdminInventoryManagementService
{
    private readonly ApplicationDbContext _context;
    private readonly IInventoryTransactionService _transactionService;

    // Purpose:
    // Initializes AdminInventoryManagementService and retains the injected dependencies
    // required to perform its work. Implements administrator catalogue and inventory
    // workflows for parts, service-centre stock, stock movements, adjustments, and
    // transaction history.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates AdminInventoryManagementService.
    //
    // Inputs:
    // - context: The Entity Framework Core database context used for AutoCare queries and
    // persistence.
    // - transactionService: The inventory transaction entity being mapped or returned.
    //
    // Process:
    // 1. Stores dependencies supplied by ASP.NET Core dependency injection so later
    // operations can reuse the configured database, Identity, notification, email, logging,
    // or storage components.
    //
    // Returns:
    // - A fully initialized AdminInventoryManagementService instance ready to execute service
    // operations.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public AdminInventoryManagementService(
        ApplicationDbContext context,
        IInventoryTransactionService transactionService
    )
    {
        // Step: Retain the injected context dependency so later operations can reuse the
        // configured component.
        _context = context;
        // Step: Retain the injected transaction service dependency so later operations can
        // reuse the configured component.
        _transactionService = transactionService;
    }

    // Purpose:
    // Retrieves a filtered and paginated part catalogue for administrator inventory screens.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminInventoryManagementService abstraction.
    //
    // Inputs:
    // - search: Optional search text used to narrow the returned records.
    // - isActive: The Boolean value that controls or filters the is active state.
    // - pageNumber: A pagination value controlling which records are returned and how many
    // records appear in the page.
    // - pageSize: A pagination value controlling which records are returned and how many
    // records appear in the page.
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
    // 5. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous AdminInventoryPage<Part> value used by the calling controller,
    // background task, or service.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    public async Task<AdminInventoryPage<Part>> GetPartsAsync(
        string? search,
        bool? isActive,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default
    )
    {
        pageNumber = Math.Max(pageNumber, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = _context.Parts
            .AsNoTracking()
            .AsQueryable();

        if (isActive.HasValue)
        {
            query = query.Where(part =>
                part.IsActive == isActive.Value
            );
        }

        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (!string.IsNullOrWhiteSpace(search))
        {
            var normalizedSearch = search.Trim().ToUpperInvariant();

            query = query.Where(part =>
                part.PartNumber.ToUpper().Contains(normalizedSearch) ||
                part.Name.ToUpper().Contains(normalizedSearch) ||
                (
                    part.Category != null &&
                    part.Category.ToUpper().Contains(normalizedSearch)
                )
            );
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(part => part.Name)
            .ThenBy(part => part.PartNumber)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        // Step: Map the approved fields into the result contract returned to the caller.
        return new AdminInventoryPage<Part>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        };
    }

    // Purpose:
    // Retrieves one part catalogue record by ID.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminInventoryManagementService abstraction.
    //
    // Inputs:
    // - partId: The unique identifier of the part record involved in the operation.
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
    // - An asynchronous Part? value used by the calling controller, background task, or
    // service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public async Task<Part?> GetPartAsync(
        Guid partId,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        return await _context.Parts
            .AsNoTracking()
            .FirstOrDefaultAsync(
                part => part.PartId == partId,
                cancellationToken
            );
    }

    // Purpose:
    // Validates and creates a new master part record while enforcing normalized part-number
    // uniqueness.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminInventoryManagementService abstraction.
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
    // 3. Uses no-tracking queries for read-only data so Entity Framework does not retain
    // unnecessary change-tracking state.
    // 4. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 5. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 6. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<AdminInventoryOperationResult<Part>> representing either the successful
    // workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    public async Task<AdminInventoryOperationResult<Part>> CreatePartAsync(
        CreatePartRequest request,
        CancellationToken cancellationToken = default
    )
    {
        if (!HasValidPartDetails(request.PartNumber, request.Name) ||
            request.UnitPrice < 0 ||
            request.ReorderLevel < 0)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminInventoryOperationResult<Part>.Failed(
                AdminInventoryFailure.InvalidPartDetails
            );
        }

        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var partNumber = NormalizePartNumber(request.PartNumber);

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var partNumberExists = await _context.Parts
            .AsNoTracking()
            .AnyAsync(
                part => part.PartNumber.ToUpper() == partNumber,
                cancellationToken
            );

        // Step: Prevent a duplicate record or conflicting assignment before creating or
        // updating application data.
        if (partNumberExists)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminInventoryOperationResult<Part>.Failed(
                AdminInventoryFailure.PartNumberAlreadyExists
            );
        }

        var part = new Part
        {
            PartNumber = partNumber,
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            Name = request.Name.Trim(),
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            Category = NormalizeOptionalValue(request.Category),
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            UnitPrice = RoundCurrency(request.UnitPrice),
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            ReorderLevel = request.ReorderLevel,
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            IsActive = true
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        };

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        _context.Parts.Add(part);

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return AdminInventoryOperationResult<Part>.Success(part);
    }

    // Purpose:
    // Validates and updates an existing part while enforcing uniqueness and preserving its
    // catalogue identity.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminInventoryManagementService abstraction.
    //
    // Inputs:
    // - partId: The unique identifier of the part record involved in the operation.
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
    // 5. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 6. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<AdminInventoryOperationResult<Part>> representing either the successful
    // workflow value or a stable expected failure.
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
    public async Task<AdminInventoryOperationResult<Part>> UpdatePartAsync(
        Guid partId,
        UpdatePartRequest request,
        CancellationToken cancellationToken = default
    )
    {
        if (!HasValidPartDetails(request.PartNumber, request.Name) ||
            request.UnitPrice < 0 ||
            request.ReorderLevel < 0)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminInventoryOperationResult<Part>.Failed(
                AdminInventoryFailure.InvalidPartDetails
            );
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var part = await _context.Parts.FirstOrDefaultAsync(
            existingPart => existingPart.PartId == partId,
            cancellationToken
        );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (part is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminInventoryOperationResult<Part>.Failed(
                AdminInventoryFailure.PartNotFound
            );
        }

        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var partNumber = NormalizePartNumber(request.PartNumber);

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var partNumberExists = await _context.Parts
            .AsNoTracking()
            .AnyAsync(
                existingPart =>
                    existingPart.PartId != partId &&
                    existingPart.PartNumber.ToUpper() == partNumber,
                cancellationToken
            );

        // Step: Prevent a duplicate record or conflicting assignment before creating or
        // updating application data.
        if (partNumberExists)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminInventoryOperationResult<Part>.Failed(
                AdminInventoryFailure.PartNumberAlreadyExists
            );
        }

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        part.PartNumber = partNumber;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        part.Name = request.Name.Trim();
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        part.Category = NormalizeOptionalValue(request.Category);
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        part.UnitPrice = RoundCurrency(request.UnitPrice);
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        part.ReorderLevel = request.ReorderLevel;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        part.UpdatedAt = DateTimeOffset.UtcNow;

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return AdminInventoryOperationResult<Part>.Success(part);
    }

    // Purpose:
    // Activates or deactivates a part without deleting historical inventory or transaction
    // references.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminInventoryManagementService abstraction.
    //
    // Inputs:
    // - partId: The unique identifier of the part record involved in the operation.
    // - request: The request DTO containing values submitted by the controller or calling
    // workflow.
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
    // - A Task<AdminInventoryOperationResult<Part>> representing either the successful
    // workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    public async Task<AdminInventoryOperationResult<Part>>
        UpdatePartStatusAsync(
            Guid partId,
            UpdatePartStatusRequest request,
            CancellationToken cancellationToken = default
        )
    {
        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (!request.IsActive.HasValue)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminInventoryOperationResult<Part>.Failed(
                AdminInventoryFailure.PartStatusRequired
            );
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var part = await _context.Parts.FirstOrDefaultAsync(
            existingPart => existingPart.PartId == partId,
            cancellationToken
        );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (part is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminInventoryOperationResult<Part>.Failed(
                AdminInventoryFailure.PartNotFound
            );
        }

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        if (part.IsActive != request.IsActive.Value)
        {
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            part.IsActive = request.IsActive.Value;
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            part.UpdatedAt = DateTimeOffset.UtcNow;

            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            await _context.SaveChangesAsync(cancellationToken);
        }

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return AdminInventoryOperationResult<Part>.Success(part);
    }

    // Purpose:
    // Retrieves active service centres that can participate in inventory operations.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminInventoryManagementService abstraction.
    //
    // Inputs:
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
    // - An asynchronous IReadOnlyList<ServiceCentre> value used by the calling controller,
    // background task, or service.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public async Task<IReadOnlyList<ServiceCentre>>
        GetActiveServiceCentresAsync(
            CancellationToken cancellationToken = default
        )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        return await _context.ServiceCentres
            .AsNoTracking()
            .Where(serviceCentre => serviceCentre.IsActive)
            .OrderBy(serviceCentre => serviceCentre.City)
            .ThenBy(serviceCentre => serviceCentre.Name)
            .ToListAsync(cancellationToken);
    }

    // Purpose:
    // Retrieves a filtered and paginated stock view for one service centre.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminInventoryManagementService abstraction.
    //
    // Inputs:
    // - serviceCentreId: The unique identifier of the service centre record involved in the
    // operation.
    // - lowStockOnly: The Boolean value that controls or filters the low stock only state.
    // - partIsActive: The Boolean value that controls or filters the part is active state.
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
    // - A Task< AdminInventoryOperationResult< AdminInventoryPage<ServiceCentreInventory> > >
    // representing either the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    public async Task<
        AdminInventoryOperationResult<
            AdminInventoryPage<ServiceCentreInventory>
        >
    > GetServiceCentreInventoryAsync(
        Guid serviceCentreId,
        bool? lowStockOnly,
        bool? partIsActive,
        int pageNumber,
        int pageSize,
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
            return AdminInventoryOperationResult<
                AdminInventoryPage<ServiceCentreInventory>
            >.Failed(AdminInventoryFailure.ServiceCentreNotFound);
        }

        pageNumber = Math.Max(pageNumber, 1);
        pageSize = Math.Clamp(pageSize, 1, 50);

        var query = InventoryDetailsQuery()
            .Where(inventory =>
                inventory.ServiceCentreId == serviceCentreId
            );

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (partIsActive.HasValue)
        {
            query = query.Where(inventory =>
                inventory.Part.IsActive == partIsActive.Value
            );
        }

        // Step: Confirm that the requested inventory quantity is valid and available before
        // changing stock totals.
        if (lowStockOnly == true)
        {
            query = query.Where(inventory =>
                inventory.QuantityInStock - inventory.ReservedQuantity <=
                inventory.Part.ReorderLevel
            );
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderBy(inventory =>
                inventory.QuantityInStock - inventory.ReservedQuantity <=
                inventory.Part.ReorderLevel
                    ? 0
                    : 1
            )
            .ThenBy(inventory => inventory.Part.Name)
            .ThenBy(inventory => inventory.Part.PartNumber)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return AdminInventoryOperationResult<
            AdminInventoryPage<ServiceCentreInventory>
        >.Success(new AdminInventoryPage<ServiceCentreInventory>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    // Purpose:
    // Retrieves one service-centre inventory item together with its part and centre details.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminInventoryManagementService abstraction.
    //
    // Inputs:
    // - inventoryId: The unique identifier of the inventory record involved in the operation.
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
    // - An asynchronous ServiceCentreInventory? value used by the calling controller,
    // background task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public async Task<ServiceCentreInventory?> GetInventoryItemAsync(
        Guid inventoryId,
        CancellationToken cancellationToken = default
    )
    {
        return await InventoryDetailsQuery().FirstOrDefaultAsync(
            inventory =>
                inventory.ServiceCentreInventoryId == inventoryId,
            cancellationToken
        );
    }

    // Purpose:
    // Creates a part-to-service-centre inventory record after validating both records and
    // preventing duplicate stock rows.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminInventoryManagementService abstraction.
    //
    // Inputs:
    // - serviceCentreId: The unique identifier of the service centre record involved in the
    // operation.
    // - adminUserId: The authenticated application user ID used for ownership, authorization,
    // or audit attribution.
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
    // 3. Starts a database transaction when several related changes must either all succeed
    // or all roll back.
    // 4. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 5. Applies the related inventory movement through the shared transaction service so
    // quantities and audit history remain consistent.
    // 6. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 7. Commits the transaction only after all related database operations complete
    // successfully.
    // 8. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<AdminInventoryOperationResult<ServiceCentreInventory>> representing either the
    // successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    public async Task<AdminInventoryOperationResult<ServiceCentreInventory>>
        AddInventoryItemAsync(
            Guid serviceCentreId,
            string adminUserId,
            CreateServiceCentreInventoryRequest request,
            CancellationToken cancellationToken = default
        )
    {
        EnsureAdminUserId(adminUserId);

        // Step: Begin a database transaction so all related state changes succeed or roll
        // back together.
        if (request.PartId == Guid.Empty)
        {
            // Step: Begin a database transaction so all related state changes succeed or roll
            // back together.
            return AdminInventoryOperationResult<ServiceCentreInventory>
                .Failed(AdminInventoryFailure.PartRequired);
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
            return AdminInventoryOperationResult<ServiceCentreInventory>
                .Failed(AdminInventoryFailure.ServiceCentreNotFound);
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (!serviceCentre.IsActive)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminInventoryOperationResult<ServiceCentreInventory>
                .Failed(AdminInventoryFailure.ServiceCentreInactive);
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var part = await _context.Parts.FirstOrDefaultAsync(
            existingPart => existingPart.PartId == request.PartId,
            cancellationToken
        );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (part is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminInventoryOperationResult<ServiceCentreInventory>
                .Failed(AdminInventoryFailure.PartNotFound);
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (!part.IsActive)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminInventoryOperationResult<ServiceCentreInventory>
                .Failed(AdminInventoryFailure.PartInactive);
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var inventoryExists = await _context.ServiceCentreInventories
            .AsNoTracking()
            .AnyAsync(
                inventory =>
                    inventory.ServiceCentreId == serviceCentreId &&
                    inventory.PartId == request.PartId,
                cancellationToken
            );

        // Step: Prevent a duplicate record or conflicting assignment before creating or
        // updating application data.
        if (inventoryExists)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminInventoryOperationResult<ServiceCentreInventory>
                .Failed(AdminInventoryFailure.InventoryAlreadyExists);
        }

        var inventory = new ServiceCentreInventory
        {
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            ServiceCentreId = serviceCentreId,
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            PartId = request.PartId,
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            QuantityInStock = 0,
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            ReservedQuantity = 0
        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        };

        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        _context.ServiceCentreInventories.Add(inventory);

        // Step: Confirm that the requested inventory quantity is valid and available before
        // changing stock totals.
        if (request.QuantityInStock > 0)
        {
            _transactionService.RecordStockIn(
                // Step: Persist the validated entity changes through the current Entity
                // Framework unit of work.
                inventory,
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                request.QuantityInStock,
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                adminUserId,
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                "Initial inventory stock."
            );
        }

        // Step: Commit the transaction only after every related database operation has
        // completed successfully.
        await _context.SaveChangesAsync(cancellationToken);
        // Step: Commit the transaction only after every related database operation has
        // completed successfully.
        await transaction.CommitAsync(cancellationToken);

        inventory.ServiceCentre = serviceCentre;
        inventory.Part = part;

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return AdminInventoryOperationResult<ServiceCentreInventory>
            .Success(inventory);
    }

    // Purpose:
    // Adds received stock to an inventory item and records an auditable stock-in transaction.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminInventoryManagementService abstraction.
    //
    // Inputs:
    // - inventoryId: The unique identifier of the inventory record involved in the operation.
    // - adminUserId: The authenticated application user ID used for ownership, authorization,
    // or audit attribution.
    // - request: The request DTO containing values submitted by the controller or calling
    // workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Starts a database transaction when several related changes must either all succeed
    // or all roll back.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Applies the related inventory movement through the shared transaction service so
    // quantities and audit history remain consistent.
    // 5. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 6. Commits the transaction only after all related database operations complete
    // successfully.
    // 7. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<AdminInventoryOperationResult<InventoryTransaction>> representing either the
    // successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    public async Task<AdminInventoryOperationResult<InventoryTransaction>>
        StockInAsync(
            Guid inventoryId,
            string adminUserId,
            CreateInventoryStockInRequest request,
            CancellationToken cancellationToken = default
        )
    {
        EnsureAdminUserId(adminUserId);

        // Step: Begin a database transaction so all related state changes succeed or roll
        // back together.
        if (request.Quantity <= 0)
        {
            // Step: Begin a database transaction so all related state changes succeed or roll
            // back together.
            return AdminInventoryOperationResult<InventoryTransaction>
                .Failed(AdminInventoryFailure.InvalidStockInQuantity);
        }

        // Step: Begin a database transaction so all related state changes succeed or roll
        // back together.
        await using var transaction = await _context.Database
            .BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken
            );

        var inventory = await GetTrackedInventoryWithDetailsAsync(
            inventoryId,
            cancellationToken
        );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (inventory is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminInventoryOperationResult<InventoryTransaction>
                .Failed(AdminInventoryFailure.InventoryNotFound);
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (!inventory.ServiceCentre.IsActive)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminInventoryOperationResult<InventoryTransaction>
                .Failed(AdminInventoryFailure.ServiceCentreInactive);
        }

        // Step: Enforce the allowed workflow state before applying the requested transition.
        if (!inventory.Part.IsActive)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminInventoryOperationResult<InventoryTransaction>
                .Failed(AdminInventoryFailure.PartInactive);
        }

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        var createdTransaction = _transactionService.RecordStockIn(
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            inventory,
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            request.Quantity,
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            adminUserId,
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            request.Notes
        );

        // Step: Commit the transaction only after every related database operation has
        // completed successfully.
        await _context.SaveChangesAsync(cancellationToken);
        // Step: Commit the transaction only after every related database operation has
        // completed successfully.
        await transaction.CommitAsync(cancellationToken);

        var responseTransaction = await GetTransactionWithDetailsAsync(
            createdTransaction.InventoryTransactionId,
            cancellationToken
        );

        return responseTransaction is null
            ? AdminInventoryOperationResult<InventoryTransaction>
                .Failed(AdminInventoryFailure.InventoryNotFound)
            : AdminInventoryOperationResult<InventoryTransaction>
                .Success(responseTransaction);
    }

    // Purpose:
    // Applies a controlled positive or negative stock adjustment and records the reason in
    // inventory history.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminInventoryManagementService abstraction.
    //
    // Inputs:
    // - inventoryId: The unique identifier of the inventory record involved in the operation.
    // - adminUserId: The authenticated application user ID used for ownership, authorization,
    // or audit attribution.
    // - request: The request DTO containing values submitted by the controller or calling
    // workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Starts a database transaction when several related changes must either all succeed
    // or all roll back.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Applies the related inventory movement through the shared transaction service so
    // quantities and audit history remain consistent.
    // 5. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 6. Commits the transaction only after all related database operations complete
    // successfully.
    // 7. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<AdminInventoryOperationResult<InventoryTransaction>> representing either the
    // successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    public async Task<AdminInventoryOperationResult<InventoryTransaction>>
        AdjustAsync(
            Guid inventoryId,
            string adminUserId,
            CreateInventoryAdjustmentRequest request,
            CancellationToken cancellationToken = default
        )
    {
        EnsureAdminUserId(adminUserId);

        // Step: Begin a database transaction so all related state changes succeed or roll
        // back together.
        if (request.QuantityChange == 0)
        {
            // Step: Begin a database transaction so all related state changes succeed or roll
            // back together.
            return AdminInventoryOperationResult<InventoryTransaction>
                .Failed(AdminInventoryFailure.InvalidAdjustment);
        }

        // Step: Begin a database transaction so all related state changes succeed or roll
        // back together.
        await using var transaction = await _context.Database
            .BeginTransactionAsync(
                IsolationLevel.Serializable,
                cancellationToken
            );

        var inventory = await GetTrackedInventoryWithDetailsAsync(
            inventoryId,
            cancellationToken
        );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (inventory is null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminInventoryOperationResult<InventoryTransaction>
                .Failed(AdminInventoryFailure.InventoryNotFound);
        }

        var quantityAfter =
            (long)inventory.QuantityInStock + request.QuantityChange;

        // Step: Confirm that the requested inventory quantity is valid and available before
        // changing stock totals.
        if (quantityAfter < inventory.ReservedQuantity)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminInventoryOperationResult<InventoryTransaction>
                .Failed(AdminInventoryFailure.QuantityBelowReservedStock);
        }

        if (quantityAfter < 0 || quantityAfter > int.MaxValue)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminInventoryOperationResult<InventoryTransaction>
                .Failed(AdminInventoryFailure.InvalidAdjustment);
        }

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        var createdTransaction = _transactionService.RecordAdjustment(
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            inventory,
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            request.QuantityChange,
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            adminUserId,
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            request.Notes
        );

        // Step: Commit the transaction only after every related database operation has
        // completed successfully.
        await _context.SaveChangesAsync(cancellationToken);
        // Step: Commit the transaction only after every related database operation has
        // completed successfully.
        await transaction.CommitAsync(cancellationToken);

        var responseTransaction = await GetTransactionWithDetailsAsync(
            createdTransaction.InventoryTransactionId,
            cancellationToken
        );

        return responseTransaction is null
            ? AdminInventoryOperationResult<InventoryTransaction>
                .Failed(AdminInventoryFailure.InventoryNotFound)
            : AdminInventoryOperationResult<InventoryTransaction>
                .Success(responseTransaction);
    }

    // Purpose:
    // Retrieves filtered inventory transaction history with pagination and related part,
    // centre, booking, and actor data.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IAdminInventoryManagementService abstraction.
    //
    // Inputs:
    // - inventoryId: The unique identifier of the inventory record involved in the operation.
    // - transactionType: The inventory transaction entity being mapped or returned.
    // - from: The from date or time value used by the workflow.
    // - to: The to date or time value used by the workflow.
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
    // - A Task< AdminInventoryOperationResult< AdminInventoryPage<InventoryTransaction> > >
    // representing either the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - A uniqueness, duplicate-record, scheduling, or availability rule prevents the
    // operation.
    public async Task<
        AdminInventoryOperationResult<
            AdminInventoryPage<InventoryTransaction>
        >
    > GetTransactionsAsync(
        Guid inventoryId,
        InventoryTransactionType? transactionType,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default
    )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var inventoryExists = await _context.ServiceCentreInventories
            .AsNoTracking()
            .AnyAsync(
                inventory =>
                    inventory.ServiceCentreInventoryId == inventoryId,
                cancellationToken
            );

        // Step: Prevent a duplicate record or conflicting assignment before creating or
        // updating application data.
        if (!inventoryExists)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminInventoryOperationResult<
                AdminInventoryPage<InventoryTransaction>
            >.Failed(AdminInventoryFailure.InventoryNotFound);
        }

        if (from.HasValue && to.HasValue && from.Value > to.Value)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return AdminInventoryOperationResult<
                AdminInventoryPage<InventoryTransaction>
            >.Failed(AdminInventoryFailure.InvalidTransactionDateRange);
        }

        pageNumber = Math.Max(pageNumber, 1);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var query = TransactionDetailsQuery()
            .Where(transaction =>
                transaction.ServiceCentreInventoryId == inventoryId
            );

        if (transactionType.HasValue)
        {
            query = query.Where(transaction =>
                transaction.TransactionType == transactionType.Value
            );
        }

        if (from.HasValue)
        {
            query = query.Where(transaction =>
                transaction.CreatedAt >= from.Value
            );
        }

        if (to.HasValue)
        {
            query = query.Where(transaction =>
                transaction.CreatedAt <= to.Value
            );
        }

        var totalCount = await query.CountAsync(cancellationToken);

        var items = await query
            .OrderByDescending(transaction => transaction.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return AdminInventoryOperationResult<
            AdminInventoryPage<InventoryTransaction>
        >.Success(new AdminInventoryPage<InventoryTransaction>
        {
            Items = items,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    // Purpose:
    // Builds the reusable inventory query including part and service-centre details.
    //
    // Called by:
    // Other methods inside AdminInventoryManagementService; this helper is not exposed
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
    // - A IQueryable<ServiceCentreInventory> used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private IQueryable<ServiceCentreInventory> InventoryDetailsQuery()
    {
        return _context.ServiceCentreInventories
            .AsNoTracking()
            .Include(inventory => inventory.ServiceCentre)
            .Include(inventory => inventory.Part);
    }

    // Purpose:
    // Loads a tracked inventory item with related details for a stock-changing operation.
    //
    // Called by:
    // Other methods inside AdminInventoryManagementService; this helper is not exposed
    // directly to controllers.
    //
    // Inputs:
    // - inventoryId: The unique identifier of the inventory record involved in the operation.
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
    // - An asynchronous ServiceCentreInventory? value used by the calling controller,
    // background task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private async Task<ServiceCentreInventory?>
        GetTrackedInventoryWithDetailsAsync(
            Guid inventoryId,
            CancellationToken cancellationToken
        )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        return await _context.ServiceCentreInventories
            .Include(inventory => inventory.ServiceCentre)
            .Include(inventory => inventory.Part)
            .FirstOrDefaultAsync(
                inventory =>
                    inventory.ServiceCentreInventoryId == inventoryId,
                cancellationToken
            );
    }

    // Purpose:
    // Reloads one inventory transaction with all related data required by the response
    // mapper.
    //
    // Called by:
    // Other methods inside AdminInventoryManagementService; this helper is not exposed
    // directly to controllers.
    //
    // Inputs:
    // - transactionId: The unique identifier of the transaction record involved in the
    // operation.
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
    // - An asynchronous InventoryTransaction? value used by the calling controller,
    // background task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private async Task<InventoryTransaction?>
        GetTransactionWithDetailsAsync(
            Guid transactionId,
            CancellationToken cancellationToken
        )
    {
        return await TransactionDetailsQuery()
            .FirstOrDefaultAsync(
                transaction =>
                    transaction.InventoryTransactionId == transactionId,
                cancellationToken
            );
    }

    // Purpose:
    // Builds the reusable inventory-transaction query including related entities.
    //
    // Called by:
    // Other methods inside AdminInventoryManagementService; this helper is not exposed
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
    // - A IQueryable<InventoryTransaction> used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private IQueryable<InventoryTransaction> TransactionDetailsQuery()
    {
        return _context.InventoryTransactions
            .AsNoTracking()
            .Include(transaction => transaction.ServiceCentreInventory)
                .ThenInclude(inventory => inventory.ServiceCentre)
            .Include(transaction => transaction.ServiceCentreInventory)
                .ThenInclude(inventory => inventory.Part)
            .Include(transaction => transaction.Booking)
            .Include(transaction =>
                transaction.AdditionalRepairRecommendation
            )
            .Include(transaction => transaction.PerformedByUser);
    }

    // Purpose:
    // Checks that required part text and numeric values satisfy catalogue rules before
    // persistence.
    //
    // Called by:
    // Other methods inside AdminInventoryManagementService; this helper is not exposed
    // directly to controllers.
    //
    // Inputs:
    // - partNumber: The part number value required by this operation.
    // - name: The name value required by this operation.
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
    private static bool HasValidPartDetails(
        string? partNumber,
        string? name
    )
    {
        return !string.IsNullOrWhiteSpace(partNumber) &&
               !string.IsNullOrWhiteSpace(name);
    }

    // Purpose:
    // Trims and uppercases a part number so uniqueness checks and stored values use one
    // canonical form.
    //
    // Called by:
    // Other methods inside AdminInventoryManagementService; this helper is not exposed
    // directly to controllers.
    //
    // Inputs:
    // - partNumber: The part number value required by this operation.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A string used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private static string NormalizePartNumber(string partNumber)
    {
        return partNumber.Trim().ToUpperInvariant();
    }

    // Purpose:
    // Rounds a monetary amount to the two decimal places used by AutoCare prices and
    // inventory valuation.
    //
    // Called by:
    // Other methods inside AdminInventoryManagementService; this helper is not exposed
    // directly to controllers.
    //
    // Inputs:
    // - value: The numeric value value used by validation or calculation.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A decimal used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private static decimal RoundCurrency(decimal value)
    {
        return Math.Round(
            value,
            2,
            MidpointRounding.AwayFromZero
        );
    }

    // Purpose:
    // Trims optional text and converts empty input to null so storage and comparisons remain
    // consistent.
    //
    // Called by:
    // Other methods inside AdminInventoryManagementService; this helper is not exposed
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
    // Rejects a missing administrator user ID before an auditable inventory operation is
    // recorded.
    //
    // Called by:
    // Other methods inside AdminInventoryManagementService; this helper is not exposed
    // directly to controllers.
    //
    // Inputs:
    // - adminUserId: The authenticated application user ID used for ownership, authorization,
    // or audit attribution.
    //
    // Process:
    // 1. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    //
    // Returns:
    // - Completion when the operation has finished; state changes are visible through the
    // shared unit of work or external integration.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - Programming or guard-condition violations are rejected immediately with an exception
    // rather than producing invalid state.
    private static void EnsureAdminUserId(string adminUserId)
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
    }
}
