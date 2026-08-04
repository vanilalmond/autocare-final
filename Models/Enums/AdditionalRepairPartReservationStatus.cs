namespace AutoCare.Models.Enums;

// Purpose:
// Defines the supported additional repair part reservation status values used by AutoCare.
//
// Developer guidance:
// These values may be persisted, serialized, compared in business rules, or displayed in the UI.
// Rename or reorder values only after checking database migrations, API contracts, and integrations.
public enum AdditionalRepairPartReservationStatus
{
    // Represents the reserved state used by this workflow.
    Reserved = 1,
    // Represents the released state used by this workflow.
    Released = 2,
    // Represents the deducted state used by this workflow.
    Deducted = 3
}
