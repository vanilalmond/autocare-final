namespace AutoCare.ViewModels.ManagerOperations;

// Purpose:
// Defines the view-model contract used by AutoCare's manager operations user interface
// to present or collect information related to manager service centre performance.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class ManagerServiceCentrePerformanceViewModel
{
    // Purpose:
    // Stores the unique identifier for the related service centre record.
    public Guid ServiceCentreId { get; init; }

    // Purpose:
    // Stores the service centre name displayed to users or submitted as part of the workflow.
    public string ServiceCentreName { get; init; } = string.Empty;

    // Purpose:
    // Carries the city value between the MVC controller and Razor view.
    public string City { get; init; } = string.Empty;

    // Purpose:
    // Indicates whether is active is true for the current record or page state.
    public bool IsActive { get; init; }

    // Purpose:
    // Stores the calculated total bookings used for summaries, paging, or financial display.
    public int TotalBookings { get; init; }

    // Purpose:
    // Carries the active bookings value between the MVC controller and Razor view.
    public int ActiveBookings { get; init; }

    // Purpose:
    // Carries the completed bookings value between the MVC controller and Razor view.
    public int CompletedBookings { get; init; }
}
