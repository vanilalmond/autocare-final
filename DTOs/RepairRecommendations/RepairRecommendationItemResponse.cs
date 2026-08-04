using AutoCare.Models.Enums;

namespace AutoCare.DTOs.RepairRecommendations;

// Purpose:
// Defines the public response contract for repair recommendation item.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class RepairRecommendationItemResponse
{
    // Unique identifier of this individual recommended repair item.
    public Guid AdditionalRepairRecommendationItemId { get; set; }

    // Identifies whether the recommended item represents labour/service work or a physical part.
    public AdditionalRepairItemType ItemType { get; set; }

    // Unique identifier of the part in the master parts catalogue.
    // This value may be omitted when the related information is unavailable or not applicable.
    public Guid? PartId { get; set; }

    // Unique catalogue code used to identify the part.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? PartNumber { get; set; }

    // Human-readable name of the part.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? PartName { get; set; }

    // Human-readable explanation of the service, item, transaction, or recommendation.
    public string Description { get; set; } = string.Empty;

    // Number of units requested, recommended, invoiced, or transacted.
    public decimal Quantity { get; set; }

    // Estimated price for one unit of the recommended item.
    public decimal UnitEstimatedPrice { get; set; }

    // Calculated estimated amount for this item before final invoicing.
    public decimal EstimatedLineTotal { get; set; }

    // Unique identifier of the part record at a specific service centre.
    // This value may be omitted when the related information is unavailable or not applicable.
    public Guid? ServiceCentreInventoryId { get; set; }

    // Number of units reserved for an approved repair recommendation.
    // This value may be omitted when the related information is unavailable or not applicable.
    public int? QuantityReserved { get; set; }

    // Current state of the stock reservation associated with the part item.
    // This value may be omitted when the related information is unavailable or not applicable.
    public AdditionalRepairPartReservationStatus? ReservationStatus { get; set; }
}
