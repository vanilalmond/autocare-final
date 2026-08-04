namespace AutoCare.Models.Enums;

// Purpose:
// Defines the supported invoice status values used by AutoCare.
//
// Developer guidance:
// These values may be persisted, serialized, compared in business rules, or displayed in the UI.
// Rename or reorder values only after checking database migrations, API contracts, and integrations.
public enum InvoiceStatus
{
    // Represents the draft state used by this workflow.
    Draft = 1,
    // Represents the issued state used by this workflow.
    Issued = 2,
    // Represents the paid state used by this workflow.
    Paid = 3,
    // Represents the void state used by this workflow.
    Void = 4
}
