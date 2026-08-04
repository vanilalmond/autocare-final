using AutoCare.Models.Enums;

namespace AutoCare.ViewModels.ManagerReports;

// Purpose:
// Defines the view-model contract used by AutoCare's manager reports user interface
// to present or collect information related to manager report status option.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class ManagerReportStatusOptionViewModel
{
    // Purpose:
    // Stores the current status value that controls available workflow actions.
    public BookingStatus Status { get; init; }

    // Purpose:
    // Stores the display name displayed to users or submitted as part of the workflow.
    public string DisplayName { get; init; } = string.Empty;
}
