namespace AutoCare.ViewModels.ManagerReports;

// Purpose:
// Defines the view-model contract used by AutoCare's manager reports user interface
// to present or collect information related to manager operational reports.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class ManagerOperationalReportsViewModel
{
    // Purpose:
    // Carries the filters value between the MVC controller and Razor view.
    public ManagerOperationalReportFilterViewModel Filters { get; init; }
        = new();

    // Purpose:
    // Stores the generated at timestamp or date used to track this workflow.
    public DateTimeOffset GeneratedAt { get; init; }

    // Purpose:
    // Carries the filtered booking count value between the MVC controller and Razor view.
    public int FilteredBookingCount { get; init; }

    // Purpose:
    // Carries the invoice count value between the MVC controller and Razor view.
    public int InvoiceCount { get; init; }

    // Purpose:
    // Carries the issued invoice value value between the MVC controller and Razor view.
    public decimal IssuedInvoiceValue { get; init; }

    // Purpose:
    // Carries the paid revenue value between the MVC controller and Razor view.
    public decimal PaidRevenue { get; init; }

    // Purpose:
    // Carries the outstanding invoice value value between the MVC controller and Razor view.
    public decimal OutstandingInvoiceValue { get; init; }

    // Purpose:
    // Carries the feedback count value between the MVC controller and Razor view.
    public int FeedbackCount { get; init; }

    // Purpose:
    // Carries the average rating value between the MVC controller and Razor view.
    public decimal AverageRating { get; init; }

    public IReadOnlyList<ManagerReportBookingStatusSummaryViewModel>
        BookingStatusSummary
    {
        get;
        init;
    } = Array.Empty<ManagerReportBookingStatusSummaryViewModel>();

    public IReadOnlyList<ManagerReportServiceCentreSummaryViewModel>
        ServiceCentreSummary
    {
        get;
        init;
    } = Array.Empty<ManagerReportServiceCentreSummaryViewModel>();

    public IReadOnlyList<ManagerReportMechanicSummaryViewModel>
        MechanicSummary
    {
        get;
        init;
    } = Array.Empty<ManagerReportMechanicSummaryViewModel>();

    public IReadOnlyList<ManagerReportPaymentStatusSummaryViewModel>
        PaymentStatusSummary
    {
        get;
        init;
    } = Array.Empty<ManagerReportPaymentStatusSummaryViewModel>();

    public IReadOnlyList<ManagerReportRatingSummaryViewModel>
        RatingSummary
    {
        get;
        init;
    } = Array.Empty<ManagerReportRatingSummaryViewModel>();

    public IReadOnlyList<ManagerReportBookingItemViewModel> Bookings
    {
        get;
        init;
    } = Array.Empty<ManagerReportBookingItemViewModel>();

    // Purpose:
    // Carries the page number value between the MVC controller and Razor view.
    public int PageNumber { get; init; }

    // Purpose:
    // Carries the page size value between the MVC controller and Razor view.
    public int PageSize { get; init; }

    // Purpose:
    // Stores the calculated total count used for summaries, paging, or financial display.
    public int TotalCount { get; init; }

    // Purpose:
    // Stores the calculated total pages used for summaries, paging, or financial display.
    public int TotalPages =>
        TotalCount == 0
            ? 1
            : (int)Math.Ceiling((double)TotalCount / PageSize);
}
