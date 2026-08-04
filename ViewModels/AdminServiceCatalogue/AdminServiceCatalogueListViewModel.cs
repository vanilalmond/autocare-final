namespace AutoCare.ViewModels.AdminServiceCatalogue;

// Purpose:
// Defines the view-model contract used by AutoCare's admin service catalogue user interface
// to present or collect information related to admin service catalogue list.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class AdminServiceCatalogueListViewModel
{
    public IReadOnlyList<AdminServiceCatalogueListItemViewModel>
        ServiceTypes
    {
        get;
        init;
    } = Array.Empty<AdminServiceCatalogueListItemViewModel>();

    // Purpose:
    // Stores the selected is active chosen by the user in the current form.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public bool? SelectedIsActive { get; init; }

    // Purpose:
    // Carries the active count value between the MVC controller and Razor view.
    public int ActiveCount { get; init; }

    // Purpose:
    // Carries the inactive count value between the MVC controller and Razor view.
    public int InactiveCount { get; init; }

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
