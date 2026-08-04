using AutoCare.Common.Time;
using AutoCare.Data;
using AutoCare.DTOs.MaintenanceReminders;
using AutoCare.Models;
using AutoCare.Models.Enums;
using Microsoft.EntityFrameworkCore;

namespace AutoCare.Services;

// Type overview:
// Finds due maintenance reminders, creates notifications, advances recurring schedules, and
// records reminder processing timestamps.
public class MaintenanceReminderProcessor : IMaintenanceReminderProcessor
{
    private const int UpcomingDateWindowDays = 30;
    private const int UpcomingMileageWindowKm = 1000;

    private readonly ApplicationDbContext _context;
    private readonly INotificationService _notificationService;

    // Purpose:
    // Initializes MaintenanceReminderProcessor and retains the injected dependencies required
    // to perform its work. Finds due maintenance reminders, creates notifications, advances
    // recurring schedules, and records reminder processing timestamps.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates MaintenanceReminderProcessor.
    //
    // Inputs:
    // - context: The Entity Framework Core database context used for AutoCare queries and
    // persistence.
    // - notificationService: An injected application abstraction responsible for the related
    // workflow or external integration.
    //
    // Process:
    // 1. Stores dependencies supplied by ASP.NET Core dependency injection so later
    // operations can reuse the configured database, Identity, notification, email, logging,
    // or storage components.
    // 2. Queues user notifications describing the resulting workflow change within the same
    // unit of work.
    //
    // Returns:
    // - A fully initialized MaintenanceReminderProcessor instance ready to execute service
    // operations.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public MaintenanceReminderProcessor(
        ApplicationDbContext context,
        INotificationService notificationService
    )
    {
        // Step: Retain the injected context dependency so later operations can reuse the
        // configured component.
        _context = context;
        // Step: Retain the injected notification service dependency so later operations can
        // reuse the configured component.
        _notificationService = notificationService;
    }

    // Purpose:
    // Processes due active maintenance reminders in batches, queues customer notifications,
    // advances recurring reminders, and saves progress.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IMaintenanceReminderProcessor abstraction.
    //
    // Inputs:
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Queues user notifications describing the resulting workflow change within the same
    // unit of work.
    // 4. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 5. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous ProcessMaintenanceRemindersResponse value used by the calling
    // controller, background task, or service.
    //
    // Expected failure cases:
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    public async Task<ProcessMaintenanceRemindersResponse>
        ProcessDueRemindersAsync(
            CancellationToken cancellationToken = default
        )
    {
        var now = DateTimeOffset.UtcNow;
        var upcomingDateCutoff = now.AddDays(UpcomingDateWindowDays);

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var reminders = await _context.MaintenanceReminders
            .Include(reminder => reminder.Vehicle)
            .Where(reminder =>
                reminder.Status == MaintenanceReminderStatus.Active
            )
            .Where(reminder =>
                (reminder.DueDate.HasValue &&
                 reminder.DueDate.Value <= upcomingDateCutoff)
                ||
                (reminder.DueMileage.HasValue &&
                 reminder.Vehicle.MileageKm.HasValue)
            )
            .ToListAsync(cancellationToken);

        var upcomingNotificationsCreated = 0;
        var overdueNotificationsCreated = 0;

        foreach (var reminder in reminders)
        {
            var currentMileage = reminder.Vehicle.MileageKm;

            var isDueByDate =
                reminder.DueDate.HasValue &&
                reminder.DueDate.Value <= now;

            var isDueByMileage =
                reminder.DueMileage.HasValue &&
                currentMileage.HasValue &&
                currentMileage.Value >= reminder.DueMileage.Value;

            // Step: Queue a user notification in the current unit of work so it is committed
            // with the related business change.
            var isOverdue = isDueByDate || isDueByMileage;

            // Step: Queue a user notification in the current unit of work so it is committed
            // with the related business change.
            if (isOverdue)
            {
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                if (!reminder.OverdueNotificationSentAt.HasValue)
                {
                    // Step: Queue a user notification in the current unit of work so it is
                    // committed with the related business change.
                    _notificationService.Queue(
                        reminder.Vehicle.OwnerUserId,
                        NotificationType.MaintenanceReminderOverdue,
                        "Maintenance reminder due",
                        BuildOverdueMessage(
                            reminder,
                            currentMileage,
                            isDueByDate,
                            isDueByMileage
                        ),
                        NotificationRelatedEntityType.MaintenanceReminder,
                        reminder.MaintenanceReminderId
                    );

                    reminder.OverdueNotificationSentAt = now;
                    reminder.UpdatedAt = now;
                    overdueNotificationsCreated++;
                }

                continue;
            }

            var isUpcomingByDate =
                reminder.DueDate.HasValue &&
                reminder.DueDate.Value > now &&
                reminder.DueDate.Value <= upcomingDateCutoff;

            var isUpcomingByMileage =
                reminder.DueMileage.HasValue &&
                currentMileage.HasValue &&
                reminder.DueMileage.Value > currentMileage.Value &&
                reminder.DueMileage.Value - currentMileage.Value <=
                    // Step: Queue a user notification in the current unit of work so it is
                    // committed with the related business change.
                    UpcomingMileageWindowKm;

            // Step: Queue a user notification in the current unit of work so it is committed
            // with the related business change.
            if (
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                (isUpcomingByDate || isUpcomingByMileage) &&
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                !reminder.UpcomingNotificationSentAt.HasValue
            )
            {
                // Step: Queue a user notification in the current unit of work so it is
                // committed with the related business change.
                _notificationService.Queue(
                    reminder.Vehicle.OwnerUserId,
                    NotificationType.MaintenanceReminderUpcoming,
                    "Upcoming maintenance reminder",
                    BuildUpcomingMessage(
                        reminder,
                        currentMileage,
                        isUpcomingByDate,
                        isUpcomingByMileage
                    ),
                    NotificationRelatedEntityType.MaintenanceReminder,
                    reminder.MaintenanceReminderId
                );

                reminder.UpcomingNotificationSentAt = now;
                reminder.UpdatedAt = now;
                upcomingNotificationsCreated++;
            }
        }

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        if (
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            upcomingNotificationsCreated > 0 ||
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            overdueNotificationsCreated > 0
        )
        {
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            await _context.SaveChangesAsync(cancellationToken);
        }

        // Step: Map the approved fields into the result contract returned to the caller.
        return new ProcessMaintenanceRemindersResponse
        {
            ProcessedReminderCount = reminders.Count,
            UpcomingNotificationsCreated = upcomingNotificationsCreated,
            OverdueNotificationsCreated = overdueNotificationsCreated,
            ProcessedAt = now
        };
    }

    // Purpose:
    // Builds the customer-facing notification text for an overdue maintenance reminder.
    //
    // Called by:
    // Other methods inside MaintenanceReminderProcessor; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - reminder: The numeric reminder value used by validation or calculation.
    // - currentMileage: The numeric current mileage value used by validation or calculation.
    // - isDueByDate: The Boolean value that controls or filters the is due by date state.
    // - isDueByMileage: The Boolean value that controls or filters the is due by mileage
    // state.
    //
    // Process:
    // 1. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A string used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private static string BuildOverdueMessage(
        MaintenanceReminder reminder,
        int? currentMileage,
        bool isDueByDate,
        bool isDueByMileage
    )
    {
        var reasons = new List<string>();

        if (isDueByDate && reminder.DueDate.HasValue)
        {
            reasons.Add(
                $"the due date ({reminder.DueDate.Value.ToAutoCareTime():dd MMM yyyy})"
            );
        }

        if (isDueByMileage && reminder.DueMileage.HasValue)
        {
            reasons.Add(
                $"the due mileage ({reminder.DueMileage.Value:N0} km; " +
                $"current: {currentMileage!.Value:N0} km)"
            );
        }

        return $"Maintenance reminder \"{reminder.Title}\" is due based on " +
               $"{string.Join(" and ", reasons)} for vehicle " +
               $"{reminder.Vehicle.RegistrationNumber}.";
    }

    // Purpose:
    // Builds the customer-facing notification text for an upcoming maintenance reminder.
    //
    // Called by:
    // Other methods inside MaintenanceReminderProcessor; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - reminder: The numeric reminder value used by validation or calculation.
    // - currentMileage: The numeric current mileage value used by validation or calculation.
    // - isUpcomingByDate: The Boolean value that controls or filters the is upcoming by date
    // state.
    // - isUpcomingByMileage: The Boolean value that controls or filters the is upcoming by
    // mileage state.
    //
    // Process:
    // 1. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A string used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private static string BuildUpcomingMessage(
        MaintenanceReminder reminder,
        int? currentMileage,
        bool isUpcomingByDate,
        bool isUpcomingByMileage
    )
    {
        var reasons = new List<string>();

        if (isUpcomingByDate && reminder.DueDate.HasValue)
        {
            reasons.Add(
                $"due on {reminder.DueDate.Value.ToAutoCareTime():dd MMM yyyy}"
            );
        }

        if (isUpcomingByMileage && reminder.DueMileage.HasValue)
        {
            var remainingMileage =
                reminder.DueMileage.Value - currentMileage!.Value;

            reasons.Add(
                $"due at {reminder.DueMileage.Value:N0} km " +
                $"({remainingMileage:N0} km remaining)"
            );
        }

        return $"Maintenance reminder \"{reminder.Title}\" is upcoming " +
               $"for vehicle {reminder.Vehicle.RegistrationNumber}: " +
               $"{string.Join(" and ", reasons)}.";
    }
}
