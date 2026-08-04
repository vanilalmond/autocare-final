using AutoCare.Models.Enums;

namespace AutoCare.ViewModels.ManagerReports;

// Purpose:
// Defines the view-model contract used by AutoCare's manager reports user interface
// to present or collect information related to manager report booking item.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class ManagerReportBookingItemViewModel
{
    // Purpose:
    // Stores the unique identifier for the related booking record.
    public Guid BookingId { get; init; }

    // Purpose:
    // Carries the booking reference value between the MVC controller and Razor view.
    public string BookingReference { get; init; } = string.Empty;

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; init; }

    // Purpose:
    // Stores the requested appointment at timestamp or date used to track this workflow.
    public DateTimeOffset RequestedAppointmentAt { get; init; }

    // Purpose:
    // Stores the scheduled appointment at timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public DateTimeOffset? ScheduledAppointmentAt { get; init; }

    // Purpose:
    // Stores the current status value that controls available workflow actions.
    public BookingStatus Status { get; init; }

    // Purpose:
    // Stores the customer full name displayed to users or submitted as part of the workflow.
    public string CustomerFullName { get; init; } = string.Empty;

    // Purpose:
    // Carries the vehicle registration number value between the MVC controller and Razor view.
    public string VehicleRegistrationNumber { get; init; } = string.Empty;

    // Purpose:
    // Stores the service centre name displayed to users or submitted as part of the workflow.
    public string ServiceCentreName { get; init; } = string.Empty;

    // Purpose:
    // Stores the mechanic full name displayed to users or submitted as part of the workflow.
    public string MechanicFullName { get; init; } = string.Empty;

    // Purpose:
    // Carries the estimated service total value between the MVC controller and Razor view.
    public decimal EstimatedServiceTotal { get; init; }

    // Purpose:
    // Carries the invoice number value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? InvoiceNumber { get; init; }

    // Purpose:
    // Stores the current invoice status value that controls available workflow actions.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public InvoiceStatus? InvoiceStatus { get; init; }

    // Purpose:
    // Carries the invoice total value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public decimal? InvoiceTotal { get; init; }
}
