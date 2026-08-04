namespace AutoCare.ViewModels.ManagerReports;

// Purpose:
// Defines the view-model contract used by AutoCare's manager reports user interface
// to present or collect information related to manager report rating summary.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class ManagerReportRatingSummaryViewModel
{
    // Purpose:
    // Carries the rating value between the MVC controller and Razor view.
    public int Rating { get; init; }

    // Purpose:
    // Carries the count value between the MVC controller and Razor view.
    public int Count { get; init; }
}
