namespace AutoCare.ViewModels.ManagerReports;

// Purpose:
// Defines the view-model contract used by AutoCare's manager reports user interface
// to present or collect information related to manager report mechanic option.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class ManagerReportMechanicOptionViewModel
{
    // Purpose:
    // Stores the unique identifier for the related mechanic user record.
    public string MechanicUserId { get; init; } = string.Empty;

    // Purpose:
    // Stores the full name displayed to users or submitted as part of the workflow.
    public string FullName { get; init; } = string.Empty;

    // Purpose:
    // Carries the email value between the MVC controller and Razor view.
    public string Email { get; init; } = string.Empty;

    // Purpose:
    // Indicates whether is active is true for the current record or page state.
    public bool IsActive { get; init; }
}
