using AutoCare.Models.Enums;

namespace AutoCare.ViewModels.CustomerCare;

// Purpose:
// Defines the view-model contract used by AutoCare's customer care user interface
// to present or collect information related to customer reminders list.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CustomerRemindersListViewModel
{
    // Purpose:
    // Contains the reminders displayed or processed by the current page or operation.
    public IReadOnlyList<CustomerReminderItemViewModel> Reminders { get; init; }
        = Array.Empty<CustomerReminderItemViewModel>();

    // Purpose:
    // Stores the current selected status value that controls available workflow actions.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public MaintenanceReminderStatus? SelectedStatus { get; init; }

    // Purpose:
    // Carries the due only value between the MVC controller and Razor view.
    public bool DueOnly { get; init; }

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
