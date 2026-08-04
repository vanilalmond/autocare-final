using AutoCare.Services;

namespace AutoCare.ViewModels.AdminUsers;

// Purpose:
// Defines the view-model contract used by AutoCare's admin users user interface
// to present or collect information related to admin users list.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class AdminUsersListViewModel
{
    // Purpose:
    // Carries the users value between the MVC controller and Razor view.
    public IReadOnlyList<AdminManagedUser> Users { get; init; }
        = Array.Empty<AdminManagedUser>();

    // Purpose:
    // Carries the search value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? Search { get; init; }

    // Purpose:
    // Stores the selected role chosen by the user in the current form.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? SelectedRole { get; init; }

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
