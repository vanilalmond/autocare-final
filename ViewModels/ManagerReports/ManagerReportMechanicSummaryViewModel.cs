namespace AutoCare.ViewModels.ManagerReports;

// Purpose:
// Defines the view-model contract used by AutoCare's manager reports user interface
// to present or collect information related to manager report mechanic summary.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class ManagerReportMechanicSummaryViewModel
{
    // Purpose:
    // Stores the unique identifier for the related mechanic user record.
    public string MechanicUserId { get; init; } = string.Empty;

    // Purpose:
    // Stores the mechanic full name displayed to users or submitted as part of the workflow.
    public string MechanicFullName { get; init; } = string.Empty;

    // Purpose:
    // Stores the calculated total assigned bookings used for summaries, paging, or financial display.
    public int TotalAssignedBookings { get; init; }

    // Purpose:
    // Carries the active bookings value between the MVC controller and Razor view.
    public int ActiveBookings { get; init; }

    // Purpose:
    // Carries the completed bookings value between the MVC controller and Razor view.
    public int CompletedBookings { get; init; }

    // Purpose:
    // Carries the completion rate value between the MVC controller and Razor view.
    public decimal CompletionRate =>
        TotalAssignedBookings == 0
            ? 0m
            : Math.Round(
                (decimal)CompletedBookings /
                    TotalAssignedBookings * 100m,
                1,
                MidpointRounding.AwayFromZero
            );
}
