using AutoCare.DTOs.Inventory;
using AutoCare.DTOs.Parts;
using AutoCare.Models;

namespace AutoCare.Services;

// Type overview:
// Maps part, inventory, and stock-transaction entities into the response contracts returned
// by administration APIs and pages.
public static class AdminInventoryResponseMapper
{
    // Purpose:
    // Maps internal application data into the to part response contract so callers receive
    // only the intended fields.
    //
    // Called by:
    // Controllers or services when internal entities must be converted into public response
    // DTOs.
    //
    // Inputs:
    // - part: The master part entity being mapped or validated.
    //
    // Process:
    // 1. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A PartResponse used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static PartResponse ToPartResponse(Part part)
    {
        // Step: Map the approved fields into the result contract returned to the caller.
        return new PartResponse
        {
            PartId = part.PartId,
            PartNumber = part.PartNumber,
            Name = part.Name,
            Category = part.Category,
            UnitPrice = part.UnitPrice,
            ReorderLevel = part.ReorderLevel,
            IsActive = part.IsActive,
            CreatedAt = part.CreatedAt,
            UpdatedAt = part.UpdatedAt
        };
    }

    // Purpose:
    // Maps internal application data into the to inventory response contract so callers
    // receive only the intended fields.
    //
    // Called by:
    // Controllers or services when internal entities must be converted into public response
    // DTOs.
    //
    // Inputs:
    // - inventory: The service-centre inventory entity involved in the stock operation.
    //
    // Process:
    // 1. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A ServiceCentreInventoryResponse used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static ServiceCentreInventoryResponse ToInventoryResponse(
        ServiceCentreInventory inventory
    )
    {
        // Step: Map the approved fields into the result contract returned to the caller.
        return new ServiceCentreInventoryResponse
        {
            ServiceCentreInventoryId =
                inventory.ServiceCentreInventoryId,
            ServiceCentreId = inventory.ServiceCentreId,
            ServiceCentreName =
                inventory.ServiceCentre?.Name ?? string.Empty,
            PartId = inventory.PartId,
            PartNumber = inventory.Part?.PartNumber ?? string.Empty,
            PartName = inventory.Part?.Name ?? string.Empty,
            PartCategory = inventory.Part?.Category,
            UnitPrice = inventory.Part?.UnitPrice ?? 0m,
            ReorderLevel = inventory.Part?.ReorderLevel ?? 0,
            PartIsActive = inventory.Part?.IsActive ?? false,
            QuantityInStock = inventory.QuantityInStock,
            ReservedQuantity = inventory.ReservedQuantity,
            AvailableQuantity = inventory.AvailableQuantity,
            IsLowStock = inventory.IsLowStock,
            CreatedAt = inventory.CreatedAt,
            UpdatedAt = inventory.UpdatedAt
        };
    }

    // Purpose:
    // Maps internal application data into the to transaction response contract so callers
    // receive only the intended fields.
    //
    // Called by:
    // Controllers or services when internal entities must be converted into public response
    // DTOs.
    //
    // Inputs:
    // - transaction: The inventory transaction entity being mapped or returned.
    //
    // Process:
    // 1. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A InventoryTransactionResponse used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public static InventoryTransactionResponse ToTransactionResponse(
        InventoryTransaction transaction
    )
    {
        // Step: Map the approved fields into the result contract returned to the caller.
        return new InventoryTransactionResponse
        {
            InventoryTransactionId = transaction.InventoryTransactionId,
            ServiceCentreInventoryId =
                transaction.ServiceCentreInventoryId,
            ServiceCentreId =
                transaction.ServiceCentreInventory?.ServiceCentreId ??
                Guid.Empty,
            ServiceCentreName =
                transaction.ServiceCentreInventory?.ServiceCentre?.Name ??
                string.Empty,
            PartId =
                transaction.ServiceCentreInventory?.PartId ??
                Guid.Empty,
            PartNumber =
                transaction.ServiceCentreInventory?.Part?.PartNumber ??
                string.Empty,
            PartName =
                transaction.ServiceCentreInventory?.Part?.Name ??
                string.Empty,
            TransactionType = transaction.TransactionType,
            QuantityInStockChange = transaction.QuantityInStockChange,
            ReservedQuantityChange = transaction.ReservedQuantityChange,
            QuantityInStockBefore = transaction.QuantityInStockBefore,
            QuantityInStockAfter = transaction.QuantityInStockAfter,
            ReservedQuantityBefore = transaction.ReservedQuantityBefore,
            ReservedQuantityAfter = transaction.ReservedQuantityAfter,
            AvailableQuantityAfter = Math.Max(
                0,
                transaction.QuantityInStockAfter -
                transaction.ReservedQuantityAfter
            ),
            BookingId = transaction.BookingId,
            BookingReference = transaction.Booking?.BookingReference,
            AdditionalRepairRecommendationId =
                transaction.AdditionalRepairRecommendationId,
            AdditionalRepairRecommendationTitle =
                transaction.AdditionalRepairRecommendation?.Title,
            PerformedByUserId = transaction.PerformedByUserId,
            PerformedByFullName =
                transaction.PerformedByUser?.FullName,
            Notes = transaction.Notes,
            CreatedAt = transaction.CreatedAt
        };
    }
}
