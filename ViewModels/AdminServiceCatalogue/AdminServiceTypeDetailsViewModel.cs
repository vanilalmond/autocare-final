using AutoCare.Models;

namespace AutoCare.ViewModels.AdminServiceCatalogue;

// Purpose:
// Defines the view-model contract used by AutoCare's admin service catalogue user interface
// to present or collect information related to admin service type details.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class AdminServiceTypeDetailsViewModel
{
    // Purpose:
    // Carries the service type value between the MVC controller and Razor view.
    public ServiceType ServiceType { get; init; } = null!;

    // Purpose:
    // Carries the booking usage count value between the MVC controller and Razor view.
    public int BookingUsageCount { get; init; }
}
