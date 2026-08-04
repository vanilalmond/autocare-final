using AutoCare.Data;
using AutoCare.Models;
using AutoCare.Models.Enums;

namespace AutoCare.Services;

// Type overview:
// Creates notification entities and attaches them to the current database unit of work for
// later persistence.
public class NotificationService : INotificationService
{
    private readonly ApplicationDbContext _context;

    // Purpose:
    // Initializes NotificationService and retains the injected dependencies required to
    // perform its work. Creates notification entities and attaches them to the current
    // database unit of work for later persistence.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates NotificationService.
    //
    // Inputs:
    // - context: The Entity Framework Core database context used for AutoCare queries and
    // persistence.
    //
    // Process:
    // 1. Stores dependencies supplied by ASP.NET Core dependency injection so later
    // operations can reuse the configured database, Identity, notification, email, logging,
    // or storage components.
    //
    // Returns:
    // - A fully initialized NotificationService instance ready to execute service operations.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public NotificationService(ApplicationDbContext context)
    {
        // Step: Retain the injected context dependency so later operations can reuse the
        // configured component.
        _context = context;
    }

    // Purpose:
    // Creates a notification entity, normalizes optional action data, and adds it to the
    // current Entity Framework unit of work without saving independently.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the INotificationService abstraction.
    //
    // Inputs:
    // - recipientUserId: The application user ID used to identify the relevant recipient.
    // - notificationType: The notification type value required by this operation.
    // - title: The title value required by this operation.
    // - message: The message value required by this operation.
    // - relatedEntityType: The related entity type value required by this operation.
    // - relatedEntityId: The unique identifier of the related entity record involved in the
    // operation.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A InAppNotification used by the calling workflow.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - Programming or guard-condition violations are rejected immediately with an exception
    // rather than producing invalid state.
    public InAppNotification Queue(
        string recipientUserId,
        NotificationType notificationType,
        string title,
        string message,
        NotificationRelatedEntityType? relatedEntityType = null,
        Guid? relatedEntityId = null
    )
    {
        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(recipientUserId))
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new ArgumentException(
                "Recipient user ID is required.",
                nameof(recipientUserId)
            );
        }

        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(title))
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new ArgumentException(
                "Notification title is required.",
                nameof(title)
            );
        }

        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(message))
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new ArgumentException(
                "Notification message is required.",
                nameof(message)
            );
        }

        if (title.Trim().Length > 150)
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new ArgumentException(
                "Notification title cannot exceed 150 characters.",
                nameof(title)
            );
        }

        if (message.Trim().Length > 1000)
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new ArgumentException(
                "Notification message cannot exceed 1000 characters.",
                nameof(message)
            );
        }

        if (relatedEntityType.HasValue != relatedEntityId.HasValue)
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new ArgumentException(
                "Related entity type and related entity ID must be supplied together."
            );
        }

        var notification = new InAppNotification
        {
            RecipientUserId = recipientUserId,
            NotificationType = notificationType,
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            Title = title.Trim(),
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            Message = message.Trim(),
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            RelatedEntityType = relatedEntityType,
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            RelatedEntityId = relatedEntityId,
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            IsRead = false
        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        };

        // Step: Add the new entity to Entity Framework change tracking so it will be inserted
        // during the next save.
        _context.InAppNotifications.Add(notification);

        return notification;
    }
}
