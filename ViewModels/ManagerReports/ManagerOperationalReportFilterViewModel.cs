using AutoCare.Models.Enums;

namespace AutoCare.ViewModels.ManagerReports;

// Purpose:
// Defines the view-model contract used by AutoCare's manager reports user interface
// to present or collect information related to manager operational report filter.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class ManagerOperationalReportFilterViewModel
{
    // Purpose:
    // Stores the start date timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateOnly? StartDate { get; set; }

    // Purpose:
    // Stores the end date timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateOnly? EndDate { get; set; }

    // Purpose:
    // Stores the current status value that controls available workflow actions.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public BookingStatus? Status { get; set; }

    // Purpose:
    // Stores the unique identifier for the related service centre record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public Guid? ServiceCentreId { get; set; }

    // Purpose:
    // Stores the unique identifier for the related mechanic user record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? MechanicUserId { get; set; }

    public IReadOnlyList<ManagerReportStatusOptionViewModel>
        StatusOptions
    {
        get;
        set;
    } = Array.Empty<ManagerReportStatusOptionViewModel>();

    public IReadOnlyList<ManagerReportServiceCentreOptionViewModel>
        ServiceCentreOptions
    {
        get;
        set;
    } = Array.Empty<ManagerReportServiceCentreOptionViewModel>();

    public IReadOnlyList<ManagerReportMechanicOptionViewModel>
        MechanicOptions
    {
        get;
        set;
    } = Array.Empty<ManagerReportMechanicOptionViewModel>();
}
