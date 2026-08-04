using AutoCare.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the additional repair part reservation domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class AdditionalRepairPartReservation
{
    // Purpose:
    // Stores the unique identifier for the related additional repair part reservation record.
    [Key]
    public Guid AdditionalRepairPartReservationId { get; set; }
        = Guid.NewGuid();

    // Purpose:
    // Stores the unique identifier for the related additional repair recommendation item record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid AdditionalRepairRecommendationItemId { get; set; }

    // Purpose:
    // Stores the recommendation item value used by the additional repair part reservation contract.
    public AdditionalRepairRecommendationItem RecommendationItem { get; set; }
        = null!;

    // Purpose:
    // Stores the unique identifier for the related service centre inventory record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid ServiceCentreInventoryId { get; set; }

    // Purpose:
    // Stores the service centre inventory value used by the additional repair part reservation contract.
    public ServiceCentreInventory ServiceCentreInventory { get; set; }
        = null!;

    // Purpose:
    // Stores the quantity reserved value used by the additional repair part reservation contract.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(1, int.MaxValue)]
    public int QuantityReserved { get; set; }

    // Purpose:
    // Stores the current status value that controls available workflow actions.
    public AdditionalRepairPartReservationStatus Status { get; set; }
        = AdditionalRepairPartReservationStatus.Reserved;

    // Purpose:
    // Stores the reserved at timestamp or date used to track this workflow.
    public DateTimeOffset ReservedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the released at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? ReleasedAt { get; set; }

    // Purpose:
    // Stores the deducted at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? DeductedAt { get; set; }

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the updated at timestamp or date used to track this workflow.
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;
}
