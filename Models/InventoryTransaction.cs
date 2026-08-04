using AutoCare.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the inventory transaction domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class InventoryTransaction
{
    // Purpose:
    // Stores the unique identifier for the related inventory transaction record.
    [Key]
    public Guid InventoryTransactionId { get; set; } = Guid.NewGuid();

    // Purpose:
    // Stores the unique identifier for the related service centre inventory record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid ServiceCentreInventoryId { get; set; }

    // Purpose:
    // Stores the service centre inventory value used by the inventory transaction contract.
    public ServiceCentreInventory ServiceCentreInventory { get; set; } = null!;

    // Purpose:
    // Stores the transaction type value used by the inventory transaction contract.
    // Validation: The submitted value must be supplied.
    [Required]
    public InventoryTransactionType TransactionType { get; set; }

    // Signed physical-stock change. For example:
    // StockIn = positive, StockDeduction = negative,
    // Reservation / ReservationRelease = 0.
    // Purpose:
    // Stores the quantity in stock change value used by the inventory transaction contract.
    public int QuantityInStockChange { get; set; }

    // Signed reservation change. For example:
    // Reservation = positive, ReservationRelease = negative.
    // Purpose:
    // Stores the reserved quantity change value used by the inventory transaction contract.
    public int ReservedQuantityChange { get; set; }

    // Purpose:
    // Stores the quantity in stock before value used by the inventory transaction contract.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(0, int.MaxValue)]
    public int QuantityInStockBefore { get; set; }

    // Purpose:
    // Stores the quantity in stock after value used by the inventory transaction contract.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(0, int.MaxValue)]
    public int QuantityInStockAfter { get; set; }

    // Purpose:
    // Stores the reserved quantity before value used by the inventory transaction contract.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(0, int.MaxValue)]
    public int ReservedQuantityBefore { get; set; }

    // Purpose:
    // Stores the reserved quantity after value used by the inventory transaction contract.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(0, int.MaxValue)]
    public int ReservedQuantityAfter { get; set; }

    // Purpose:
    // Stores the unique identifier for the related booking record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public Guid? BookingId { get; set; }

    // Purpose:
    // Stores the booking value used by the inventory transaction contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public ServiceBooking? Booking { get; set; }

    // Purpose:
    // Stores the unique identifier for the related additional repair recommendation record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public Guid? AdditionalRepairRecommendationId { get; set; }

    public AdditionalRepairRecommendation?
        AdditionalRepairRecommendation { get; set; }

    // Nullable for future automated processes, such as scheduled stock checks.
    // Purpose:
    // Stores the unique identifier for the related performed by user record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? PerformedByUserId { get; set; }

    // Purpose:
    // Stores the performed by user value used by the inventory transaction contract.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public ApplicationUser? PerformedByUser { get; set; }

    // Purpose:
    // Stores the notes displayed to users or submitted as part of the workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [MaxLength(500)]
    public string? Notes { get; set; }

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
