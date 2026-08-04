namespace AutoCare.Models.Enums;

// Purpose:
// Defines the supported media asset status values used by AutoCare.
//
// Developer guidance:
// These values may be persisted, serialized, compared in business rules, or displayed in the UI.
// Rename or reorder values only after checking database migrations, API contracts, and integrations.
public enum MediaAssetStatus
{
    // Represents the pending upload state used by this workflow.
    PendingUpload = 1,
    // Represents the available state used by this workflow.
    Available = 2,
    // Represents the failed state used by this workflow.
    Failed = 3,
    // Represents the deleted state used by this workflow.
    Deleted = 4
}
