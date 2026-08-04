namespace AutoCare.ViewModels.ManagerOperations;

// Purpose:
// Defines the view-model contract used by AutoCare's manager operations user interface
// to present or collect information related to manager mechanic workload.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class ManagerMechanicWorkloadViewModel
{
    // Purpose:
    // Stores the unique identifier for the related mechanic user record.
    public string MechanicUserId { get; init; } = string.Empty;

    // Purpose:
    // Stores the mechanic full name displayed to users or submitted as part of the workflow.
    public string MechanicFullName { get; init; } = string.Empty;

    // Purpose:
    // Carries the mechanic email value between the MVC controller and Razor view.
    public string MechanicEmail { get; init; } = string.Empty;

    // Purpose:
    // Carries the assigned bookings value between the MVC controller and Razor view.
    public int AssignedBookings { get; init; }

    // Purpose:
    // Carries the in progress bookings value between the MVC controller and Razor view.
    public int InProgressBookings { get; init; }

    // Purpose:
    // Carries the active workload value between the MVC controller and Razor view.
    public int ActiveWorkload => AssignedBookings + InProgressBookings;
}
