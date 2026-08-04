namespace AutoCare.Models.Enums;

// Purpose:
// Defines the supported maintenance reminder status values used by AutoCare.
//
// Developer guidance:
// These values may be persisted, serialized, compared in business rules, or displayed in the UI.
// Rename or reorder values only after checking database migrations, API contracts, and integrations.
public enum MaintenanceReminderStatus
{
    // Represents the active state used by this workflow.
    Active = 1,
    // Represents the completed state used by this workflow.
    Completed = 2,
    // Represents the dismissed state used by this workflow.
    Dismissed = 3,
    // Represents the cancelled state used by this workflow.
    Cancelled = 4
}
