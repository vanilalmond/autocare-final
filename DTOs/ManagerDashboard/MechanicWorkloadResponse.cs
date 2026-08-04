namespace AutoCare.DTOs.ManagerDashboard;

// Purpose:
// Defines the public response contract for a mechanic and the booking counts used to assess workload.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class MechanicWorkloadResponse
{
    // Identity user ID of the mechanic selected or assigned to the booking.
    public string MechanicUserId { get; set; } = string.Empty;

    // Display name of the mechanic associated with the booking or update.
    public string MechanicFullName { get; set; } = string.Empty;

    // Email address of the mechanic assigned to the work.
    public string MechanicEmail { get; set; } = string.Empty;

    // Total number of bookings currently assigned to the mechanic.
    public int AssignedBookings { get; set; }

    // Number of mechanic bookings currently marked as in progress.
    public int InProgressBookings { get; set; }

    public int ActiveWorkload => AssignedBookings + InProgressBookings;
}
