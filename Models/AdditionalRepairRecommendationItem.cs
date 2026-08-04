using AutoCare.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the additional repair recommendation item domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class AdditionalRepairRecommendationItem
{
    // Purpose:
    // Stores the unique identifier for the related additional repair recommendation item record.
    [Key]
    public Guid AdditionalRepairRecommendationItemId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the unique identifier for the related additional repair recommendation record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid AdditionalRepairRecommendationId { get; set; }

    // Purpose:
    // Stores the recommendation value used by the additional repair recommendation item contract.
    public AdditionalRepairRecommendation Recommendation { get; set; } = null!;

    // Purpose:
    // Stores the item type value used by the additional repair recommendation item contract.
    public AdditionalRepairItemType ItemType { get; set; }

    // Purpose:
    // Stores the description displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(150)]
    public string Description { get; set; } = string.Empty;

    // Purpose:
    // Stores the quantity value used by the additional repair recommendation item contract.
    public decimal Quantity { get; set; } = 1m;

    // Purpose:
    // Stores the unit estimated price value used by the additional repair recommendation item contract.
    public decimal UnitEstimatedPrice { get; set; }

    // Purpose:
    // Stores the estimated line total value used by the additional repair recommendation item contract.
    public decimal EstimatedLineTotal { get; set; }

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Required by the API only when ItemType is Part.
    // Labour and Other items keep this null.
    // Purpose:
    // Stores the unique identifier for the related part record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public Guid? PartId { get; set; }

    // Purpose:
    // Stores the part value used by the additional repair recommendation item contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public Part? Part { get; set; }

    // A part-type recommendation item can create only one inventory reservation.
    // Purpose:
    // Stores the part reservation value used by the additional repair recommendation item contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public AdditionalRepairPartReservation? PartReservation { get; set; }
}
