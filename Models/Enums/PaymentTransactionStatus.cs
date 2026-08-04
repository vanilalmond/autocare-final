namespace AutoCare.Models.Enums;

// Purpose:
// Defines the supported payment transaction status values used by AutoCare.
//
// Developer guidance:
// These values may be persisted, serialized, compared in business rules, or displayed in the UI.
// Rename or reorder values only after checking database migrations, API contracts, and integrations.
public enum PaymentTransactionStatus
{
    // Represents the pending state used by this workflow.
    Pending = 1,
    // Represents the succeeded state used by this workflow.
    Succeeded = 2,
    // Represents the failed state used by this workflow.
    Failed = 3,
    // Represents the cancelled state used by this workflow.
    Cancelled = 4,
    // Represents the refunded state used by this workflow.
    Refunded = 5
}
