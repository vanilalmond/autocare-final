namespace AutoCare.ViewModels.ManagerOperations;

// Purpose:
// Defines the view-model contract used by AutoCare's manager operations user interface
// to present or collect information related to manager rating distribution.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class ManagerRatingDistributionViewModel
{
    // Purpose:
    // Carries the rating value between the MVC controller and Razor view.
    public int Rating { get; init; }

    // Purpose:
    // Carries the count value between the MVC controller and Razor view.
    public int Count { get; init; }
}
