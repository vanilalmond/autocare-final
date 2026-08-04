namespace AutoCare.Models.Enums;

// Purpose:
// Defines the supported inventory transaction type values used by AutoCare.
//
// Developer guidance:
// These values may be persisted, serialized, compared in business rules, or displayed in the UI.
// Rename or reorder values only after checking database migrations, API contracts, and integrations.
public enum InventoryTransactionType
{
    // Represents the stock in state used by this workflow.
    StockIn = 1,
    // Represents the adjustment increase state used by this workflow.
    AdjustmentIncrease = 2,
    // Represents the adjustment decrease state used by this workflow.
    AdjustmentDecrease = 3,
    // Represents the reservation state used by this workflow.
    Reservation = 4,
    // Represents the reservation release state used by this workflow.
    ReservationRelease = 5,
    // Represents the stock deduction state used by this workflow.
    StockDeduction = 6
}
