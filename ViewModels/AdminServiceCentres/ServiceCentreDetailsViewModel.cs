using AutoCare.Models;

namespace AutoCare.ViewModels.AdminServiceCentres;

// Purpose:
// Defines the view-model contract used by AutoCare's admin service centres user interface
// to present or collect information related to service centre details.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class ServiceCentreDetailsViewModel
{
    // Purpose:
    // Carries the service centre value between the MVC controller and Razor view.
    public ServiceCentre ServiceCentre { get; init; } = null!;

    public IReadOnlyList<ServiceCentreMechanicAssignment>
        MechanicAssignments { get; init; }
        = Array.Empty<ServiceCentreMechanicAssignment>();

    // Purpose:
    // Carries the available mechanics value between the MVC controller and Razor view.
    public IReadOnlyList<ApplicationUser> AvailableMechanics { get; init; }
        = Array.Empty<ApplicationUser>();

    // Purpose:
    // Indicates whether can assign mechanics is true for the current record or page state.
    // The value is computed from other properties so the controller and view can share
    // the same presentation rule without duplicating the condition.
    public bool CanAssignMechanics => ServiceCentre.IsActive;
}
