using AutoCare.Models;

namespace AutoCare.Services;

// Type overview:
// Defines auditable inventory movement operations used by stock and repair workflows.
// Implementations should keep HTTP concerns in controllers and return stable domain results for
// expected business-rule failures.
public interface IInventoryTransactionService
{
    // Purpose:
    // Records a stock-in movement and increases on-hand quantity through the shared inventory
    // transaction engine.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IInventoryTransactionService contract; normally implemented by
    // InventoryTransactionService.
    //
    // Inputs:
    // - inventory: The service-centre inventory entity involved in the stock operation.
    // - quantity: The numeric quantity value used by validation or calculation.
    // - performedByUserId: The application user ID used to identify the relevant performed
    // by.
    // - notes: The notes value required by this operation.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A InventoryTransaction used by the calling workflow.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    InventoryTransaction RecordStockIn(
        ServiceCentreInventory inventory,
        int quantity,
        string performedByUserId,
        string? notes
    );

    // Purpose:
    // Records a manual quantity adjustment through the shared inventory transaction engine.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IInventoryTransactionService contract; normally implemented by
    // InventoryTransactionService.
    //
    // Inputs:
    // - inventory: The service-centre inventory entity involved in the stock operation.
    // - quantityChange: The numeric quantity change value used by validation or calculation.
    // - performedByUserId: The application user ID used to identify the relevant performed
    // by.
    // - notes: The notes value required by this operation.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A InventoryTransaction used by the calling workflow.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    InventoryTransaction RecordAdjustment(
        ServiceCentreInventory inventory,
        int quantityChange,
        string performedByUserId,
        string? notes
    );

    // Purpose:
    // Reserves available stock for an approved repair recommendation and records the
    // reservation movement.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IInventoryTransactionService contract; normally implemented by
    // InventoryTransactionService.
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
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A InventoryTransaction used by the calling workflow.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    InventoryTransaction RecordReservation(
        ServiceCentreInventory inventory,
        int quantity,
        Guid bookingId,
        Guid recommendationId,
        string performedByUserId,
        string? notes
    );

    // Purpose:
    // Releases previously reserved stock and records the reversal movement.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IInventoryTransactionService contract; normally implemented by
    // InventoryTransactionService.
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
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A InventoryTransaction used by the calling workflow.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    InventoryTransaction RecordReservationRelease(
        ServiceCentreInventory inventory,
        int quantity,
        Guid bookingId,
        Guid recommendationId,
        string performedByUserId,
        string? notes
    );

    // Purpose:
    // Deducts reserved stock when repair work is completed and records the final consumption
    // movement.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IInventoryTransactionService contract; normally implemented by
    // InventoryTransactionService.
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
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A InventoryTransaction used by the calling workflow.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    InventoryTransaction RecordStockDeduction(
        ServiceCentreInventory inventory,
        int quantity,
        Guid bookingId,
        Guid recommendationId,
        string performedByUserId,
        string? notes
    );
}
