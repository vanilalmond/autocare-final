namespace AutoCare.Models.Enums;

// Purpose:
// Defines the supported additional repair item type values used by AutoCare.
//
// Developer guidance:
// These values may be persisted, serialized, compared in business rules, or displayed in the UI.
// Rename or reorder values only after checking database migrations, API contracts, and integrations.
public enum AdditionalRepairItemType
{
    // Represents the part state used by this workflow.
    Part = 1,
    // Represents the labour state used by this workflow.
    Labour = 2,
    // Represents the other state used by this workflow.
    Other = 3
}
