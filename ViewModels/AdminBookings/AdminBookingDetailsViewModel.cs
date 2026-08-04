using AutoCare.DTOs.AdminBookings;
using AutoCare.Models;
using AutoCare.Models.Enums;

namespace AutoCare.ViewModels.AdminBookings;

// Purpose:
// Defines the view-model contract used by AutoCare's admin bookings user interface
// to present or collect information related to admin booking details.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class AdminBookingDetailsViewModel
{
    // Purpose:
    // Carries the booking value between the MVC controller and Razor view.
    public ServiceBooking Booking { get; init; } = null!;

    // Purpose:
    // Carries the eligible mechanics value between the MVC controller and Razor view.
    public IReadOnlyList<MechanicResponse> EligibleMechanics { get; init; }
        = Array.Empty<MechanicResponse>();

    // Purpose:
    // Indicates whether can confirm is true for the current record or page state.
    // The value is computed from other properties so the controller and view can share
    // the same presentation rule without duplicating the condition.
    public bool CanConfirm =>
        Booking.Status == BookingStatus.Pending;

    // Purpose:
    // Indicates whether can reject is true for the current record or page state.
    // The value is computed from other properties so the controller and view can share
    // the same presentation rule without duplicating the condition.
    public bool CanReject =>
        Booking.Status == BookingStatus.Pending;

    // Purpose:
    // Indicates whether can assign is true for the current record or page state.
    // The value is computed from other properties so the controller and view can share
    // the same presentation rule without duplicating the condition.
    public bool CanAssign =>
        Booking.Status is BookingStatus.Confirmed
            or BookingStatus.Assigned;

    // Purpose:
    // Indicates whether can apply pending reschedule is true for the current record or page state.
    // The value is computed from other properties so the controller and view can share
    // the same presentation rule without duplicating the condition.
    public bool CanApplyPendingReschedule =>
        Booking.Status == BookingStatus.Confirmed &&
        Booking.RescheduleRequests.Any(request =>
            request.Status ==
            BookingRescheduleRequestStatus.Pending
        );

    // Purpose:
    // Contains the user-facing eligible mechanics message shown when additional guidance is required.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? EligibleMechanicsMessage { get; init; }
}
