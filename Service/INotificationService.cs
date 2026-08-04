using AutoCare.Models;
using AutoCare.Models.Enums;

namespace AutoCare.Services;

// Type overview:
// Defines how a notification is queued in the current database unit of work.
// Implementations should keep HTTP concerns in controllers and return stable domain results for
// expected business-rule failures.
public interface INotificationService
{
    // Purpose:
    // Creates a notification entity, normalizes optional action data, and adds it to the
    // current Entity Framework unit of work without saving independently.
    //
    // Called by:
    // Controllers, background processors, or other services through the INotificationService
    // contract; normally implemented by NotificationService.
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
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A InAppNotification used by the calling workflow.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    InAppNotification Queue(
        string recipientUserId,
        NotificationType notificationType,
        string title,
        string message,
        NotificationRelatedEntityType? relatedEntityType = null,
        Guid? relatedEntityId = null
    );
}
