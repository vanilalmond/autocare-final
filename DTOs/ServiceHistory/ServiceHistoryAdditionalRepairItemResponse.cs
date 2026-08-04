using AutoCare.Models.Enums;

namespace AutoCare.DTOs.ServiceHistory;

// Purpose:
// Defines the public response contract for an approved additional-repair item in service history.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class ServiceHistoryAdditionalRepairItemResponse
{
    // Unique identifier of the parent additional-repair recommendation.
    public Guid AdditionalRepairRecommendationId { get; set; }

    // Unique identifier of this individual recommended repair item.
    public Guid AdditionalRepairRecommendationItemId { get; set; }

    // Title of the recommendation that contains this item.
    public string RecommendationTitle { get; set; } = string.Empty;

    // Identifies whether the recommended item represents labour/service work or a physical part.
    public AdditionalRepairItemType ItemType { get; set; }

    // Human-readable explanation of the service, item, transaction, or recommendation.
    public string Description { get; set; } = string.Empty;

    // Number of units requested, recommended, invoiced, or transacted.
    public decimal Quantity { get; set; }

    // Estimated price for one unit of the recommended item.
    public decimal UnitEstimatedPrice { get; set; }

    // Calculated estimated amount for this item before final invoicing.
    public decimal EstimatedLineTotal { get; set; }
}
