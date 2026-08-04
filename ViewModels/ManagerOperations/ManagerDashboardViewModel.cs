using AutoCare.Models.Enums;

namespace AutoCare.ViewModels.ManagerOperations;

// Purpose:
// Defines the view-model contract used by AutoCare's manager operations user interface
// to present or collect information related to manager dashboard.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class ManagerDashboardViewModel
{
    // Purpose:
    // Stores the generated at timestamp or date used to track this workflow.
    public DateTimeOffset GeneratedAt { get; init; }

    // Purpose:
    // Stores the calculated total bookings used for summaries, paging, or financial display.
    public int TotalBookings { get; init; }

    // Purpose:
    // Carries the today scheduled bookings value between the MVC controller and Razor view.
    public int TodayScheduledBookings { get; init; }

    // Purpose:
    // Carries the pending bookings value between the MVC controller and Razor view.
    public int PendingBookings { get; init; }

    // Purpose:
    // Carries the active bookings value between the MVC controller and Razor view.
    public int ActiveBookings { get; init; }

    // Purpose:
    // Carries the completed bookings value between the MVC controller and Razor view.
    public int CompletedBookings { get; init; }

    // Purpose:
    // Carries the completed estimated revenue value between the MVC controller and Razor view.
    public decimal CompletedEstimatedRevenue { get; init; }

    public IReadOnlyList<ManagerBookingStatusViewModel> BookingStatusSummary
    {
        get;
        init;
    } = Array.Empty<ManagerBookingStatusViewModel>();

    public IReadOnlyList<ManagerMechanicWorkloadViewModel> MechanicWorkloads
    {
        get;
        init;
    } = Array.Empty<ManagerMechanicWorkloadViewModel>();

    public IReadOnlyList<ManagerServiceCentrePerformanceViewModel>
        ServiceCentrePerformance
    {
        get;
        init;
    } = Array.Empty<ManagerServiceCentrePerformanceViewModel>();

    public IReadOnlyList<ManagerRecentBookingViewModel> RecentBookings
    {
        get;
        init;
    } = Array.Empty<ManagerRecentBookingViewModel>();
}
