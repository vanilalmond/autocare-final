using AutoCare.Models.Enums;

namespace AutoCare.ViewModels.ManagerOperations;

// Purpose:
// Defines the view-model contract used by AutoCare's manager operations user interface
// to present or collect information related to manager booking status.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class ManagerBookingStatusViewModel
{
    // Purpose:
    // Stores the current status value that controls available workflow actions.
    public BookingStatus Status { get; init; }

    // Purpose:
    // Carries the count value between the MVC controller and Razor view.
    public int Count { get; init; }
}
