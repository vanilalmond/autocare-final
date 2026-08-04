namespace AutoCare.Models.Enums;

// Purpose:
// Defines the supported booking status values used by AutoCare.
//
// Developer guidance:
// These values may be persisted, serialized, compared in business rules, or displayed in the UI.
// Rename or reorder values only after checking database migrations, API contracts, and integrations.
public enum BookingStatus
{
    // Represents the pending state used by this workflow.
    Pending = 1,
    // Represents the confirmed state used by this workflow.
    Confirmed = 2,
    // Represents the assigned state used by this workflow.
    Assigned = 3,
    // Represents the in progress state used by this workflow.
    InProgress = 4,
    // Represents the completed state used by this workflow.
    Completed = 5,
    // Represents the rejected state used by this workflow.
    Rejected = 6,
    // Represents the cancelled state used by this workflow.
    Cancelled = 7
}
