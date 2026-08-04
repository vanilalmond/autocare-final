using AutoCare.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the additional repair recommendation domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class AdditionalRepairRecommendation
{
    // Purpose:
    // Stores the unique identifier for the related additional repair recommendation record.
    [Key]
    public Guid AdditionalRepairRecommendationId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the unique identifier for the related booking record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid BookingId { get; set; }

    // Purpose:
    // Stores the booking value used by the additional repair recommendation contract.
    public ServiceBooking Booking { get; set; } = null!;

    // Purpose:
    // Stores the unique identifier for the related created by mechanic user record.
    // Validation: The submitted value must be supplied.
    [Required]
    public string CreatedByMechanicUserId { get; set; } = string.Empty;

    // Purpose:
    // Stores the created by mechanic user value used by the additional repair recommendation contract.
    public ApplicationUser CreatedByMechanicUser { get; set; } = null!;

    // Purpose:
    // Stores the title displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [MaxLength(150)]
    public string Title { get; set; } = string.Empty;

    // Purpose:
    // Stores the mechanic notes value used by the additional repair recommendation contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(1000)]
    public string? MechanicNotes { get; set; }

    // Purpose:
    // Stores the current status value that controls available workflow actions.
    public AdditionalRepairRecommendationStatus Status { get; set; }
        = AdditionalRepairRecommendationStatus.PendingCustomerApproval;

    // Purpose:
    // Stores the customer decision notes value used by the additional repair recommendation contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(500)]
    public string? CustomerDecisionNotes { get; set; }

    // Purpose:
    // Stores the customer responded at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? CustomerRespondedAt { get; set; }

    // Purpose:
    // Stores the estimated total amount value used by the additional repair recommendation contract.
    public decimal EstimatedTotalAmount { get; set; }

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Stores the updated at timestamp or date used to track this workflow.
    public DateTimeOffset UpdatedAt { get; set; } = DateTimeOffset.UtcNow;

    // Purpose:
    // Contains the items displayed or processed by the current page or operation.
    public ICollection<AdditionalRepairRecommendationItem> Items { get; set; }
        = new List<AdditionalRepairRecommendationItem>();

    // Purpose:
    // Stores the inventory transactions value used by the additional repair recommendation contract.
    public ICollection<InventoryTransaction> InventoryTransactions { get; set; }
        = new List<InventoryTransaction>();
}
