using AutoCare.DTOs.MaintenanceReminders;

namespace AutoCare.Services;

// Type overview:
// Defines the background processing operation for due maintenance reminders.
// Implementations should keep HTTP concerns in controllers and return stable domain results for
// expected business-rule failures.
public interface IMaintenanceReminderProcessor
{
    // Purpose:
    // Processes due active maintenance reminders in batches, queues customer notifications,
    // advances recurring reminders, and saves progress.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IMaintenanceReminderProcessor contract; normally implemented by
    // MaintenanceReminderProcessor.
    //
    // Inputs:
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - An asynchronous ProcessMaintenanceRemindersResponse value used by the calling
    // controller, background task, or service.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<ProcessMaintenanceRemindersResponse> ProcessDueRemindersAsync(
        CancellationToken cancellationToken = default
    );
}
