namespace AutoCare.Models.Enums;

// Purpose:
// Defines the supported media asset purpose values used by AutoCare.
//
// Developer guidance:
// These values may be persisted, serialized, compared in business rules, or displayed in the UI.
// Rename or reorder values only after checking database migrations, API contracts, and integrations.
public enum MediaAssetPurpose
{
    // Represents the vehicle document state used by this workflow.
    VehicleDocument = 1,
    // Represents the booking attachment state used by this workflow.
    BookingAttachment = 2,
    // Represents the repair photo state used by this workflow.
    RepairPhoto = 3,
    // Represents the progress evidence state used by this workflow.
    ProgressEvidence = 4,
    // Represents the completion evidence state used by this workflow.
    CompletionEvidence = 5,
    // Represents the other state used by this workflow.
    Other = 6
}
