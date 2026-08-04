namespace AutoCare.Models.Enums;

// Purpose:
// Defines the supported notification related entity type values used by AutoCare.
//
// Developer guidance:
// These values may be persisted, serialized, compared in business rules, or displayed in the UI.
// Rename or reorder values only after checking database migrations, API contracts, and integrations.
public enum NotificationRelatedEntityType
{
    // Represents the booking state used by this workflow.
    Booking = 1,
    // Represents the repair recommendation state used by this workflow.
    RepairRecommendation = 2,
    // Represents the reschedule request state used by this workflow.
    RescheduleRequest = 3,
    // Represents the invoice state used by this workflow.
    Invoice = 4,
    // Represents the feedback state used by this workflow.
    Feedback = 5,
    // Represents the vehicle state used by this workflow.
    Vehicle = 6,
    // Represents the system state used by this workflow.
    System = 7,
    // Represents the maintenance reminder state used by this workflow.
    MaintenanceReminder = 8
}
