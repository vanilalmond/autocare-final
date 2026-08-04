namespace AutoCare.ViewModels.ManagerOperations;

// Purpose:
// Defines the view-model contract used by AutoCare's manager operations user interface
// to present or collect information related to manager feedback list.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class ManagerFeedbackListViewModel
{
    // Purpose:
    // Stores the calculated total feedback count used for summaries, paging, or financial display.
    public int TotalFeedbackCount { get; init; }

    // Purpose:
    // Carries the average rating value between the MVC controller and Razor view.
    public decimal AverageRating { get; init; }

    public IReadOnlyList<ManagerRatingDistributionViewModel>
        RatingDistribution
    {
        get;
        init;
    } = Array.Empty<ManagerRatingDistributionViewModel>();

    public IReadOnlyList<ManagerFeedbackItemViewModel> FeedbackItems
    {
        get;
        init;
    } = Array.Empty<ManagerFeedbackItemViewModel>();

    // Purpose:
    // Stores the selected rating chosen by the user in the current form.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public int? SelectedRating { get; init; }

    // Purpose:
    // Carries the page number value between the MVC controller and Razor view.
    public int PageNumber { get; init; }

    // Purpose:
    // Carries the page size value between the MVC controller and Razor view.
    public int PageSize { get; init; }

    // Purpose:
    // Carries the filtered count value between the MVC controller and Razor view.
    public int FilteredCount { get; init; }

    // Purpose:
    // Stores the calculated total pages used for summaries, paging, or financial display.
    public int TotalPages =>
        FilteredCount == 0
            ? 1
            : (int)Math.Ceiling((double)FilteredCount / PageSize);
}
