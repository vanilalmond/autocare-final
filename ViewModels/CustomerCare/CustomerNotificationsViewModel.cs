using AutoCare.Models;

namespace AutoCare.ViewModels.CustomerCare;

// Purpose:
// Defines the view-model contract used by AutoCare's customer care user interface
// to present or collect information related to customer notifications.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CustomerNotificationsViewModel
{
    // Purpose:
    // Contains the notifications displayed or processed by the current page or operation.
    public IReadOnlyList<InAppNotification> Notifications { get; init; }
        = Array.Empty<InAppNotification>();

    // Purpose:
    // Stores the selected is read chosen by the user in the current form.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public bool? SelectedIsRead { get; init; }

    // Purpose:
    // Carries the unread count value between the MVC controller and Razor view.
    public int UnreadCount { get; init; }

    // Purpose:
    // Carries the page number value between the MVC controller and Razor view.
    public int PageNumber { get; init; }

    // Purpose:
    // Carries the page size value between the MVC controller and Razor view.
    public int PageSize { get; init; }

    // Purpose:
    // Stores the calculated total count used for summaries, paging, or financial display.
    public int TotalCount { get; init; }

    // Purpose:
    // Stores the calculated total pages used for summaries, paging, or financial display.
    public int TotalPages =>
        TotalCount == 0
            ? 1
            : (int)Math.Ceiling((double)TotalCount / PageSize);
}
