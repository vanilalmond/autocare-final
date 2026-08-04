using AutoCare.Models;
using AutoCare.Models.Enums;

namespace AutoCare.ViewModels.Mechanic;

// Purpose:
// Defines the view-model contract used by AutoCare's mechanic user interface
// to present or collect information related to mechanic booking details.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class MechanicBookingDetailsViewModel
{
    // Purpose:
    // Carries the booking value between the MVC controller and Razor view.
    public ServiceBooking Booking { get; init; } = null!;

    public IReadOnlyList<AdditionalRepairRecommendation>
        Recommendations { get; init; }
        = Array.Empty<AdditionalRepairRecommendation>();

    // Purpose:
    // Indicates whether can start is true for the current record or page state.
    // The value is computed from other properties so the controller and view can share
    // the same presentation rule without duplicating the condition.
    public bool CanStart =>
        Booking.Status == BookingStatus.Assigned;

    // Purpose:
    // Indicates whether can add progress or complete is true for the current record or page state.
    // The value is computed from other properties so the controller and view can share
    // the same presentation rule without duplicating the condition.
    public bool CanAddProgressOrComplete =>
        Booking.Status == BookingStatus.InProgress;

    // Purpose:
    // Indicates whether can create recommendation is true for the current record or page state.
    // The value is computed from other properties so the controller and view can share
    // the same presentation rule without duplicating the condition.
    public bool CanCreateRecommendation =>
        Booking.Status == BookingStatus.InProgress;
}
