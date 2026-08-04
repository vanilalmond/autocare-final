namespace AutoCare.Models.Enums;

// Purpose:
// Defines the supported notification type values used by AutoCare.
//
// Developer guidance:
// These values may be persisted, serialized, compared in business rules, or displayed in the UI.
// Rename or reorder values only after checking database migrations, API contracts, and integrations.
public enum NotificationType
{
    // Represents the booking confirmed state used by this workflow.
    BookingConfirmed = 1,
    // Represents the mechanic assigned state used by this workflow.
    MechanicAssigned = 2,
    // Represents the service started state used by this workflow.
    ServiceStarted = 3,
    // Represents the service completed state used by this workflow.
    ServiceCompleted = 4,

    // Represents the repair recommendation created state used by this workflow.
    RepairRecommendationCreated = 5,
    // Represents the repair recommendation decision state used by this workflow.
    RepairRecommendationDecision = 6,

    // Represents the reschedule request submitted state used by this workflow.
    RescheduleRequestSubmitted = 7,
    // Represents the reschedule request decision state used by this workflow.
    RescheduleRequestDecision = 8,

    // Represents the invoice issued state used by this workflow.
    InvoiceIssued = 9,
    // Represents the invoice paid state used by this workflow.
    InvoicePaid = 10,

    // Represents the feedback reminder state used by this workflow.
    FeedbackReminder = 11,
    // Represents the system state used by this workflow.
    System = 12,

    // Represents the maintenance reminder upcoming state used by this workflow.
    MaintenanceReminderUpcoming = 13,
    // Represents the maintenance reminder overdue state used by this workflow.
    MaintenanceReminderOverdue = 14
}
