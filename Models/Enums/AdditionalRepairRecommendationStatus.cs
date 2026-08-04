namespace AutoCare.Models.Enums;

// Purpose:
// Defines the supported additional repair recommendation status values used by AutoCare.
//
// Developer guidance:
// These values may be persisted, serialized, compared in business rules, or displayed in the UI.
// Rename or reorder values only after checking database migrations, API contracts, and integrations.
public enum AdditionalRepairRecommendationStatus
{
    // Represents the pending customer approval state used by this workflow.
    PendingCustomerApproval = 1,
    // Represents the approved state used by this workflow.
    Approved = 2,
    // Represents the rejected state used by this workflow.
    Rejected = 3,
    // Represents the cancelled state used by this workflow.
    Cancelled = 4
}
