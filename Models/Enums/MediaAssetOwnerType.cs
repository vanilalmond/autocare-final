namespace AutoCare.Models.Enums;

// Purpose:
// Defines the supported media asset owner type values used by AutoCare.
//
// Developer guidance:
// These values may be persisted, serialized, compared in business rules, or displayed in the UI.
// Rename or reorder values only after checking database migrations, API contracts, and integrations.
public enum MediaAssetOwnerType
{
    // Represents the vehicle state used by this workflow.
    Vehicle = 1,
    // Represents the booking state used by this workflow.
    Booking = 2,
    // Represents the progress update state used by this workflow.
    ProgressUpdate = 3,
    // Represents the feedback state used by this workflow.
    Feedback = 4,
    // Represents the invoice state used by this workflow.
    Invoice = 5
}
