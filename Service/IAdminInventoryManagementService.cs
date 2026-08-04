using AutoCare.DTOs.Inventory;
using AutoCare.DTOs.Parts;
using AutoCare.Models;
using AutoCare.Models.Enums;

namespace AutoCare.Services;

// Type overview:
// Lists expected catalogue and inventory failures returned by administrator inventory
// operations.
// Callers use these values to translate expected outcomes into controlled user or API responses.
public enum AdminInventoryFailure
{
    // No failure occurred; the operation completed successfully.
    None,
    // The supplied part details value does not satisfy the workflow rules.
    InvalidPartDetails,
    // A part number with the same unique value already exists.
    PartNumberAlreadyExists,
    // The required part record could not be found.
    PartNotFound,
    // The part status value was not supplied but is required for this operation.
    PartStatusRequired,
    // The part value was not supplied but is required for this operation.
    PartRequired,
    // The required service centre record could not be found.
    ServiceCentreNotFound,
    // Represents the expected failure condition: service centre inactive.
    ServiceCentreInactive,
    // Represents the expected failure condition: part inactive.
    PartInactive,
    // A inventory with the same unique value already exists.
    InventoryAlreadyExists,
    // The required inventory record could not be found.
    InventoryNotFound,
    // The supplied stock in quantity value does not satisfy the workflow rules.
    InvalidStockInQuantity,
    // The supplied adjustment value does not satisfy the workflow rules.
    InvalidAdjustment,
    // Represents the expected failure condition: quantity below reserved stock.
    QuantityBelowReservedStock,
    // The supplied transaction date range value does not satisfy the workflow rules.
    InvalidTransactionDateRange
}

// Type overview:
// Represents the outcome of the admin inventory workflow without using exceptions for
// expected business failures.
public sealed class AdminInventoryOperationResult<T>
{
    // Contains the data value used or returned by this service-layer type.
    public T? Data { get; private init; }

    // Contains the stable business failure code when the operation did not succeed.
    public AdminInventoryFailure Failure { get; private init; }

    // Indicates whether the operation completed successfully and a usable result value is available.
    public bool Succeeded =>
        Failure == AdminInventoryFailure.None &&
        Data is not null;

    // Purpose:
    // Creates a successful operation result containing the completed workflow value and a
    // no-failure status.
    //
    // Called by:
    // Other service methods that need to construct a consistent AdminInventoryOperationResult
    // outcome.
    //
    // Inputs:
    // - data: The data value required by this operation.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A AdminInventoryOperationResult<T> representing either the successful workflow value
    // or a stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static AdminInventoryOperationResult<T> Success(T data)
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new AdminInventoryOperationResult<T>
        {
            Data = data,
            Failure = AdminInventoryFailure.None
        };
    }

    // Purpose:
    // Creates a failed operation result containing the supplied stable business failure code
    // and no successful value.
    //
    // Called by:
    // Other service methods that need to construct a consistent AdminInventoryOperationResult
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
    // - A AdminInventoryOperationResult<T> representing either the successful workflow value
    // or a stable expected failure.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static AdminInventoryOperationResult<T> Failed(
        AdminInventoryFailure failure
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new AdminInventoryOperationResult<T>
        {
            Failure = failure
        };
    }
}

// Type overview:
// Carries one page of admin inventory records together with pagination metadata.
public sealed class AdminInventoryPage<T>
{
    // Contains the records included in the current page.
    public IReadOnlyList<T> Items { get; init; } = Array.Empty<T>();

    // Contains the one-based page number represented by this result.
    public int PageNumber { get; init; }

    // Contains the maximum number of records requested for this page.
    public int PageSize { get; init; }

    // Contains the total number of matching records before pagination is applied.
    public int TotalCount { get; init; }
}

// Type overview:
// Defines the administrator part and service-centre inventory contract implemented by
// AdminInventoryManagementService.
// Implementations should keep HTTP concerns in controllers and return stable domain results for
// expected business-rule failures.
public interface IAdminInventoryManagementService
{
    // Purpose:
    // Retrieves a filtered and paginated part catalogue for administrator inventory screens.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminInventoryManagementService contract; normally implemented by
    // AdminInventoryManagementService.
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
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - An asynchronous AdminInventoryPage<Part> value used by the calling controller,
    // background task, or service.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminInventoryPage<Part>> GetPartsAsync(
        string? search,
        bool? isActive,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Retrieves one part catalogue record by ID.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminInventoryManagementService contract; normally implemented by
    // AdminInventoryManagementService.
    //
    // Inputs:
    // - partId: The unique identifier of the part record involved in the operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - An asynchronous Part? value used by the calling controller, background task, or
    // service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<Part?> GetPartAsync(
        Guid partId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Validates and creates a new master part record while enforcing normalized part-number
    // uniqueness.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminInventoryManagementService contract; normally implemented by
    // AdminInventoryManagementService.
    //
    // Inputs:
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
    // - A Task<AdminInventoryOperationResult<Part>> representing either the successful
    // workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminInventoryOperationResult<Part>> CreatePartAsync(
        CreatePartRequest request,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Validates and updates an existing part while enforcing uniqueness and preserving its
    // catalogue identity.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminInventoryManagementService contract; normally implemented by
    // AdminInventoryManagementService.
    //
    // Inputs:
    // - partId: The unique identifier of the part record involved in the operation.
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
    // - A Task<AdminInventoryOperationResult<Part>> representing either the successful
    // workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminInventoryOperationResult<Part>> UpdatePartAsync(
        Guid partId,
        UpdatePartRequest request,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Activates or deactivates a part without deleting historical inventory or transaction
    // references.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminInventoryManagementService contract; normally implemented by
    // AdminInventoryManagementService.
    //
    // Inputs:
    // - partId: The unique identifier of the part record involved in the operation.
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
    // - A Task<AdminInventoryOperationResult<Part>> representing either the successful
    // workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminInventoryOperationResult<Part>> UpdatePartStatusAsync(
        Guid partId,
        UpdatePartStatusRequest request,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Retrieves active service centres that can participate in inventory operations.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminInventoryManagementService contract; normally implemented by
    // AdminInventoryManagementService.
    //
    // Inputs:
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - An asynchronous IReadOnlyList<ServiceCentre> value used by the calling controller,
    // background task, or service.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<IReadOnlyList<ServiceCentre>> GetActiveServiceCentresAsync(
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Retrieves a filtered and paginated stock view for one service centre.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminInventoryManagementService contract; normally implemented by
    // AdminInventoryManagementService.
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
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task< AdminInventoryOperationResult< AdminInventoryPage<ServiceCentreInventory> > >
    // representing either the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<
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
    );

    // Purpose:
    // Retrieves one service-centre inventory item together with its part and centre details.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminInventoryManagementService contract; normally implemented by
    // AdminInventoryManagementService.
    //
    // Inputs:
    // - inventoryId: The unique identifier of the inventory record involved in the operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - An asynchronous ServiceCentreInventory? value used by the calling controller,
    // background task, or service.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<ServiceCentreInventory?> GetInventoryItemAsync(
        Guid inventoryId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Creates a part-to-service-centre inventory record after validating both records and
    // preventing duplicate stock rows.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminInventoryManagementService contract; normally implemented by
    // AdminInventoryManagementService.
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
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<AdminInventoryOperationResult<ServiceCentreInventory>> representing either the
    // successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminInventoryOperationResult<ServiceCentreInventory>>
        AddInventoryItemAsync(
            Guid serviceCentreId,
            string adminUserId,
            CreateServiceCentreInventoryRequest request,
            CancellationToken cancellationToken = default
        );

    // Purpose:
    // Adds received stock to an inventory item and records an auditable stock-in transaction.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminInventoryManagementService contract; normally implemented by
    // AdminInventoryManagementService.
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
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<AdminInventoryOperationResult<InventoryTransaction>> representing either the
    // successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminInventoryOperationResult<InventoryTransaction>>
        StockInAsync(
            Guid inventoryId,
            string adminUserId,
            CreateInventoryStockInRequest request,
            CancellationToken cancellationToken = default
        );

    // Purpose:
    // Applies a controlled positive or negative stock adjustment and records the reason in
    // inventory history.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminInventoryManagementService contract; normally implemented by
    // AdminInventoryManagementService.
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
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<AdminInventoryOperationResult<InventoryTransaction>> representing either the
    // successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<AdminInventoryOperationResult<InventoryTransaction>>
        AdjustAsync(
            Guid inventoryId,
            string adminUserId,
            CreateInventoryAdjustmentRequest request,
            CancellationToken cancellationToken = default
        );

    // Purpose:
    // Retrieves filtered inventory transaction history with pagination and related part,
    // centre, booking, and actor data.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IAdminInventoryManagementService contract; normally implemented by
    // AdminInventoryManagementService.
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
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task< AdminInventoryOperationResult< AdminInventoryPage<InventoryTransaction> > >
    // representing either the successful workflow value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<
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
    );
}
