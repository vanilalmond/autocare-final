namespace AutoCare.Models.Enums;

// Purpose:
// Defines the supported service category values used by AutoCare.
//
// Developer guidance:
// These values may be persisted, serialized, compared in business rules, or displayed in the UI.
// Rename or reorder values only after checking database migrations, API contracts, and integrations.
public enum ServiceCategory
{
    // Represents the maintenance state used by this workflow.
    Maintenance = 1,
    // Represents the inspection state used by this workflow.
    Inspection = 2,
    // Represents the repair state used by this workflow.
    Repair = 3,
    // Represents the diagnostics state used by this workflow.
    Diagnostics = 4,
    // Represents the tyres state used by this workflow.
    Tyres = 5,
    // Represents the electrical state used by this workflow.
    Electrical = 6,
    // Represents the bodywork state used by this workflow.
    Bodywork = 7,
    // Represents the other state used by this workflow.
    Other = 8
}
