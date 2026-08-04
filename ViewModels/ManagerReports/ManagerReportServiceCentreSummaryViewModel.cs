namespace AutoCare.ViewModels.ManagerReports;

// Purpose:
// Defines the view-model contract used by AutoCare's manager reports user interface
// to present or collect information related to manager report service centre summary.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class ManagerReportServiceCentreSummaryViewModel
{
    // Purpose:
    // Stores the unique identifier for the related service centre record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public Guid? ServiceCentreId { get; init; }

    // Purpose:
    // Stores the service centre name displayed to users or submitted as part of the workflow.
    public string ServiceCentreName { get; init; } = string.Empty;

    // Purpose:
    // Stores the calculated total bookings used for summaries, paging, or financial display.
    public int TotalBookings { get; init; }

    // Purpose:
    // Carries the active bookings value between the MVC controller and Razor view.
    public int ActiveBookings { get; init; }

    // Purpose:
    // Carries the completed bookings value between the MVC controller and Razor view.
    public int CompletedBookings { get; init; }

    // Purpose:
    // Carries the completion rate value between the MVC controller and Razor view.
    public decimal CompletionRate =>
        TotalBookings == 0
            ? 0m
            : Math.Round(
                (decimal)CompletedBookings / TotalBookings * 100m,
                1,
                MidpointRounding.AwayFromZero
            );
}
