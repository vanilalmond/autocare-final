using AutoCare.Models.Enums;

namespace AutoCare.DTOs.Inventory;

// Purpose:
// Defines the public response contract for inventory transaction.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class InventoryTransactionResponse
{
    // Unique identifier of the inventory transaction audit record.
    public Guid InventoryTransactionId { get; set; }

    // Unique identifier of the part record at a specific service centre.
    public Guid ServiceCentreInventoryId { get; set; }

    // Unique identifier of the service centre associated with the record.
    public Guid ServiceCentreId { get; set; }

    // Display name of the selected service centre.
    public string ServiceCentreName { get; set; } = string.Empty;

    // Unique identifier of the part in the master parts catalogue.
    public Guid PartId { get; set; }

    // Unique catalogue code used to identify the part.
    public string PartNumber { get; set; } = string.Empty;

    // Human-readable name of the part.
    public string PartName { get; set; } = string.Empty;

    // Classification describing the reason for the inventory movement.
    public InventoryTransactionType TransactionType { get; set; }

    // Signed change made to the physical stock quantity.
    public int QuantityInStockChange { get; set; }

    // Signed change made to the reserved stock quantity.
    public int ReservedQuantityChange { get; set; }

    // Physical stock quantity immediately before the transaction.
    public int QuantityInStockBefore { get; set; }

    // Physical stock quantity immediately after the transaction.
    public int QuantityInStockAfter { get; set; }

    // Reserved stock quantity immediately before the transaction.
    public int ReservedQuantityBefore { get; set; }

    // Reserved stock quantity immediately after the transaction.
    public int ReservedQuantityAfter { get; set; }

    // Available stock quantity immediately after the transaction was applied.
    public int AvailableQuantityAfter { get; set; }

    // Unique identifier of the booking associated with this contract.
    // This value may be omitted when the related information is unavailable or not applicable.
    public Guid? BookingId { get; set; }

    // Human-readable booking reference displayed to users and support staff.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? BookingReference { get; set; }

    // Unique identifier of the parent additional-repair recommendation.
    // This value may be omitted when the related information is unavailable or not applicable.
    public Guid? AdditionalRepairRecommendationId { get; set; }

    // Display title of the related additional-repair recommendation.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? AdditionalRepairRecommendationTitle { get; set; }

    // Identity user ID of the user who performed the inventory transaction.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? PerformedByUserId { get; set; }

    // Display name of the user who performed the inventory transaction.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? PerformedByFullName { get; set; }

    // Optional contextual notes associated with the operation or record.
    public string? Notes { get; set; }

    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; set; }
}
