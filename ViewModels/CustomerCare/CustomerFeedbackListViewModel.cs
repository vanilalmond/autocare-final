using AutoCare.Models;

namespace AutoCare.ViewModels.CustomerCare;

// Purpose:
// Defines the view-model contract used by AutoCare's customer care user interface
// to present or collect information related to customer feedback list.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CustomerFeedbackListViewModel
{
    // Purpose:
    // Carries the feedbacks value between the MVC controller and Razor view.
    public IReadOnlyList<ServiceFeedback> Feedbacks { get; init; }
        = Array.Empty<ServiceFeedback>();

    // Purpose:
    // Carries the eligible bookings value between the MVC controller and Razor view.
    public IReadOnlyList<ServiceBooking> EligibleBookings { get; init; }
        = Array.Empty<ServiceBooking>();
}
