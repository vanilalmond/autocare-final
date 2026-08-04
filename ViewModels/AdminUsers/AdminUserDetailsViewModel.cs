using AutoCare.Services;

namespace AutoCare.ViewModels.AdminUsers;

// Purpose:
// Defines the view-model contract used by AutoCare's admin users user interface
// to present or collect information related to admin user details.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class AdminUserDetailsViewModel
{
    // Purpose:
    // Carries the managed user value between the MVC controller and Razor view.
    public AdminManagedUser ManagedUser { get; init; } = null!;

    // Purpose:
    // Indicates whether is current signed in user is true for the current record or page state.
    public bool IsCurrentSignedInUser { get; init; }
}
