namespace AutoCare.DTOs.MaintenanceReminders;

// Purpose:
// Defines the public response contract for the outcome of a maintenance-reminder processing run.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class ProcessMaintenanceRemindersResponse
{
    // Number of maintenance reminders evaluated during the processing run.
    public int ProcessedReminderCount { get; set; }

    // Number of upcoming-maintenance notifications created by the processing run.
    public int UpcomingNotificationsCreated { get; set; }

    // Number of overdue notifications created by the processing run.
    public int OverdueNotificationsCreated { get; set; }

    // UTC timestamp indicating when the reminder-processing run completed.
    public DateTimeOffset ProcessedAt { get; set; }
}
