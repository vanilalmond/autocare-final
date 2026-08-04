using AutoCare.Data;
using AutoCare.Models;
using AutoCare.Models.Enums;

namespace AutoCare.Services;

// Type overview:
// Applies validated stock movements to service-centre inventory and records an auditable
// transaction entry for every stock change.
public class InventoryTransactionService : IInventoryTransactionService
{
    private readonly ApplicationDbContext _context;

    // Purpose:
    // Initializes InventoryTransactionService and retains the injected dependencies required
    // to perform its work. Applies validated stock movements to service-centre inventory and
    // records an auditable transaction entry for every stock change.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates InventoryTransactionService.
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
    // - A fully initialized InventoryTransactionService instance ready to execute service
    // operations.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public InventoryTransactionService(ApplicationDbContext context)
    {
        // Step: Retain the injected context dependency so later operations can reuse the
        // configured component.
        _context = context;
    }

    // Purpose:
    // Records a stock-in movement and increases on-hand quantity through the shared inventory
    // transaction engine.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // InventoryTransactionService contract; normally implemented by
    // nventoryTransactionService.
    //
    // Inputs:
    // - inventory: The service-centre inventory entity involved in the stock operation.
    // - quantity: The numeric quantity value used by validation or calculation.
    // - performedByUserId: The application user ID used to identify the relevant performed
    // by.
    // - notes: The notes value required by this operation.
    //
    // Process:
    // 1. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A InventoryTransaction used by the calling workflow.
    //
    // Expected failure cases:
    // - Programming or guard-condition violations are rejected immediately with an exception
    // rather than producing invalid state.
    public InventoryTransaction RecordStockIn(
        ServiceCentreInventory inventory,
        int quantity,
        string performedByUserId,
        string? notes
    )
    {
        if (quantity <= 0)
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "Stock-in quantity must be greater than zero."
            );
        }

        return ApplyTransaction(
            inventory,
            InventoryTransactionType.StockIn,
            quantityInStockChange: quantity,
            reservedQuantityChange: 0,
            performedByUserId,
            notes
        );
    }

    // Purpose:
    // Records a manual quantity adjustment through the shared inventory transaction engine.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // InventoryTransactionService contract; normally implemented by
    // nventoryTransactionService.
    //
    // Inputs:
    // - inventory: The service-centre inventory entity involved in the stock operation.
    // - quantityChange: The numeric quantity change value used by validation or calculation.
    // - performedByUserId: The application user ID used to identify the relevant performed
    // by.
    // - notes: The notes value required by this operation.
    //
    // Process:
    // 1. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A InventoryTransaction used by the calling workflow.
    //
    // Expected failure cases:
    // - Programming or guard-condition violations are rejected immediately with an exception
    // rather than producing invalid state.
    public InventoryTransaction RecordAdjustment(
        ServiceCentreInventory inventory,
        int quantityChange,
        string performedByUserId,
        string? notes
    )
    {
        if (quantityChange == 0)
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new ArgumentOutOfRangeException(
                nameof(quantityChange),
                "Inventory adjustment cannot be zero."
            );
        }

        var transactionType = quantityChange > 0
            ? InventoryTransactionType.AdjustmentIncrease
            : InventoryTransactionType.AdjustmentDecrease;

        return ApplyTransaction(
            inventory,
            transactionType,
            quantityInStockChange: quantityChange,
            reservedQuantityChange: 0,
            performedByUserId,
            notes
        );
    }

    // Purpose:
    // Reserves available stock for an approved repair recommendation and records the
    // reservation movement.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // InventoryTransactionService contract; normally implemented by
    // nventoryTransactionService.
    //
    // Inputs:
    // - inventory: The service-centre inventory entity involved in the stock operation.
    // - quantity: The numeric quantity value used by validation or calculation.
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - recommendationId: The unique identifier of the recommendation record involved in the
    // operation.
    // - performedByUserId: The application user ID used to identify the relevant performed
    // by.
    // - notes: The notes value required by this operation.
    //
    // Process:
    // 1. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A InventoryTransaction used by the calling workflow.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - Programming or guard-condition violations are rejected immediately with an exception
    // rather than producing invalid state.
    public InventoryTransaction RecordReservation(
        ServiceCentreInventory inventory,
        int quantity,
        Guid bookingId,
        Guid recommendationId,
        string performedByUserId,
        string? notes
    )
    {
        ValidateReferenceIds(bookingId, recommendationId);

        if (quantity <= 0)
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "Reservation quantity must be greater than zero."
            );
        }

        // Step: Confirm that the requested inventory quantity is valid and available before
        // changing stock totals.
        if (inventory.AvailableQuantity < quantity)
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new InvalidOperationException(
                "Insufficient available stock to reserve the requested quantity."
            );
        }

        return ApplyTransaction(
            inventory,
            InventoryTransactionType.Reservation,
            quantityInStockChange: 0,
            reservedQuantityChange: quantity,
            performedByUserId,
            notes,
            bookingId,
            recommendationId
        );
    }

    // Purpose:
    // Releases previously reserved stock and records the reversal movement.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // InventoryTransactionService contract; normally implemented by
    // nventoryTransactionService.
    //
    // Inputs:
    // - inventory: The service-centre inventory entity involved in the stock operation.
    // - quantity: The numeric quantity value used by validation or calculation.
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - recommendationId: The unique identifier of the recommendation record involved in the
    // operation.
    // - performedByUserId: The application user ID used to identify the relevant performed
    // by.
    // - notes: The notes value required by this operation.
    //
    // Process:
    // 1. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A InventoryTransaction used by the calling workflow.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - Programming or guard-condition violations are rejected immediately with an exception
    // rather than producing invalid state.
    public InventoryTransaction RecordReservationRelease(
        ServiceCentreInventory inventory,
        int quantity,
        Guid bookingId,
        Guid recommendationId,
        string performedByUserId,
        string? notes
    )
    {
        ValidateReferenceIds(bookingId, recommendationId);

        if (quantity <= 0)
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "Reservation release quantity must be greater than zero."
            );
        }

        // Step: Confirm that the requested inventory quantity is valid and available before
        // changing stock totals.
        if (inventory.ReservedQuantity < quantity)
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new InvalidOperationException(
                "Reserved quantity is lower than the quantity being released."
            );
        }

        return ApplyTransaction(
            inventory,
            InventoryTransactionType.ReservationRelease,
            quantityInStockChange: 0,
            reservedQuantityChange: -quantity,
            performedByUserId,
            notes,
            bookingId,
            recommendationId
        );
    }

    // Purpose:
    // Deducts reserved stock when repair work is completed and records the final consumption
    // movement.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // InventoryTransactionService contract; normally implemented by
    // nventoryTransactionService.
    //
    // Inputs:
    // - inventory: The service-centre inventory entity involved in the stock operation.
    // - quantity: The numeric quantity value used by validation or calculation.
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - recommendationId: The unique identifier of the recommendation record involved in the
    // operation.
    // - performedByUserId: The application user ID used to identify the relevant performed
    // by.
    // - notes: The notes value required by this operation.
    //
    // Process:
    // 1. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A InventoryTransaction used by the calling workflow.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - Programming or guard-condition violations are rejected immediately with an exception
    // rather than producing invalid state.
    public InventoryTransaction RecordStockDeduction(
        ServiceCentreInventory inventory,
        int quantity,
        Guid bookingId,
        Guid recommendationId,
        string performedByUserId,
        string? notes
    )
    {
        ValidateReferenceIds(bookingId, recommendationId);

        if (quantity <= 0)
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new ArgumentOutOfRangeException(
                nameof(quantity),
                "Stock deduction quantity must be greater than zero."
            );
        }

        // Step: Confirm that the requested inventory quantity is valid and available before
        // changing stock totals.
        if (inventory.QuantityInStock < quantity ||
            inventory.ReservedQuantity < quantity)
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new InvalidOperationException(
                "The requested reserved stock is not available for deduction."
            );
        }

        return ApplyTransaction(
            inventory,
            InventoryTransactionType.StockDeduction,
            quantityInStockChange: -quantity,
            reservedQuantityChange: -quantity,
            performedByUserId,
            notes,
            bookingId,
            recommendationId
        );
    }

    // Purpose:
    // Validates and applies an inventory quantity movement, updates stock totals, and creates
    // the auditable transaction record.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // InventoryTransactionService contract; normally implemented by
    // nventoryTransactionService.
    //
    // Inputs:
    // - inventory: The service-centre inventory entity involved in the stock operation.
    // - transactionType: The inventory transaction entity being mapped or returned.
    // - quantityInStockChange: The numeric quantity in stock change value used by validation
    // or calculation.
    // - reservedQuantityChange: The numeric reserved quantity change value used by validation
    // or calculation.
    // - performedByUserId: The application user ID used to identify the relevant performed
    // by.
    // - notes: The notes value required by this operation.
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - recommendationId: The unique identifier of the recommendation record involved in the
    // operation.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A InventoryTransaction used by the calling workflow.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - Programming or guard-condition violations are rejected immediately with an exception
    // rather than producing invalid state.
    private InventoryTransaction ApplyTransaction(
        ServiceCentreInventory inventory,
        InventoryTransactionType transactionType,
        int quantityInStockChange,
        int reservedQuantityChange,
        string performedByUserId,
        string? notes,
        Guid? bookingId = null,
        Guid? recommendationId = null
    )
    {
        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(performedByUserId))
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new ArgumentException(
                "A user is required for an inventory transaction.",
                nameof(performedByUserId)
            );
        }

        var quantityInStockBefore = inventory.QuantityInStock;
        var reservedQuantityBefore = inventory.ReservedQuantity;

        var quantityInStockAfter = checked(
            quantityInStockBefore + quantityInStockChange
        );

        var reservedQuantityAfter = checked(
            reservedQuantityBefore + reservedQuantityChange
        );

        // Step: Confirm that the requested inventory quantity is valid and available before
        // changing stock totals.
        if (quantityInStockAfter < 0 || reservedQuantityAfter < 0)
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new InvalidOperationException(
                "Inventory quantities cannot be negative."
            );
        }

        // Step: Confirm that the requested inventory quantity is valid and available before
        // changing stock totals.
        if (quantityInStockAfter < reservedQuantityAfter)
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new InvalidOperationException(
                "Quantity in stock cannot be lower than reserved quantity."
            );
        }

        var now = DateTimeOffset.UtcNow;

        inventory.QuantityInStock = quantityInStockAfter;
        inventory.ReservedQuantity = reservedQuantityAfter;
        inventory.UpdatedAt = now;

        var transaction = new InventoryTransaction
        {
            ServiceCentreInventoryId =
                inventory.ServiceCentreInventoryId,
            TransactionType = transactionType,
            QuantityInStockChange = quantityInStockChange,
            ReservedQuantityChange = reservedQuantityChange,
            QuantityInStockBefore = quantityInStockBefore,
            QuantityInStockAfter = quantityInStockAfter,
            ReservedQuantityBefore = reservedQuantityBefore,
            ReservedQuantityAfter = reservedQuantityAfter,
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            BookingId = bookingId,
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            AdditionalRepairRecommendationId = recommendationId,
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            PerformedByUserId = performedByUserId,
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            Notes = NormalizeOptionalValue(notes),
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            CreatedAt = now
        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        };

        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        _context.InventoryTransactions.Add(transaction);

        return transaction;
    }

    // Purpose:
    // Checks that transaction-specific booking and recommendation reference IDs are supplied
    // consistently.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // InventoryTransactionService contract; normally implemented by
    // nventoryTransactionService.
    //
    // Inputs:
    // - bookingId: The unique identifier of the booking record involved in the operation.
    // - recommendationId: The unique identifier of the recommendation record involved in the
    // operation.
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
    // - Programming or guard-condition violations are rejected immediately with an exception
    // rather than producing invalid state.
    private static void ValidateReferenceIds(
        Guid bookingId,
        Guid recommendationId
    )
    {
        if (bookingId == Guid.Empty || recommendationId == Guid.Empty)
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new ArgumentException(
                "A booking and repair recommendation reference are required."
            );
        }
    }

    // Purpose:
    // Trims optional text and converts empty input to null so storage and comparisons remain
    // consistent.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // InventoryTransactionService contract; normally implemented by
    // nventoryTransactionService.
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
