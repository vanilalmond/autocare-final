using AutoCare.Models;
using AutoCare.Models.Enums;

namespace AutoCare.ViewModels.Bookings;

// Purpose:
// Defines the view-model contract used by AutoCare's bookings user interface
// to present or collect information related to customer booking details.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CustomerBookingDetailsViewModel
{
    // Purpose:
    // Carries the booking value between the MVC controller and Razor view.
    public ServiceBooking Booking { get; init; } = null!;

    public IReadOnlyList<BookingRescheduleRequest> RescheduleRequests
    {
        get;
        init;
    } = Array.Empty<BookingRescheduleRequest>();

    // Purpose:
    // Indicates whether can cancel or reschedule is true for the current record or page state.
    // The value is computed from other properties so the controller and view can share
    // the same presentation rule without duplicating the condition.
    public bool CanCancelOrReschedule =>
        Booking.Status is BookingStatus.Pending
            or BookingStatus.Confirmed;
}
