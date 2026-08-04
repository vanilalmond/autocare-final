using AutoCare.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.RepairRecommendations;

// Purpose:
// Defines the API request contract used when describing one service or part item in an additional-repair recommendation.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class CreateRepairRecommendationItemRequest
{
    // Identifies whether the recommended item represents labour/service work or a physical part.
    // Validation: The value is required.
    [Required]
    public AdditionalRepairItemType ItemType { get; set; }

    // Required only when ItemType is Part.
    // Unique identifier of the part in the master parts catalogue.
    // This value may be omitted when the related information is unavailable or not applicable.
    public Guid? PartId { get; set; }

    // Human-readable explanation of the service, item, transaction, or recommendation.
    // Validation: The value is required; length must be between 2 and 150 characters.
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Description { get; set; } = string.Empty;

    // Number of units requested, recommended, invoiced, or transacted.
    // Validation: The value must remain between 0.01 and 99999.
    [Range(typeof(decimal), "0.01", "99999")]
    public decimal Quantity { get; set; }

    // Estimated price for one unit of the recommended item.
    // Validation: The value must remain between 0 and 999999.
    [Range(typeof(decimal), "0", "999999")]
    public decimal UnitEstimatedPrice { get; set; }
}
