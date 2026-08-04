namespace AutoCare.DTOs.ServiceCentres;

// Purpose:
// Defines the public response contract for the assignment of a mechanic to a service centre.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class ServiceCentreMechanicAssignmentResponse
{
    // Unique identifier of the mechanic-to-service-centre assignment.
    public Guid ServiceCentreMechanicAssignmentId { get; set; }

    // Unique identifier of the service centre associated with the record.
    public Guid ServiceCentreId { get; set; }

    // Display name of the selected service centre.
    public string ServiceCentreName { get; set; } = string.Empty;

    // Identity user ID of the mechanic selected or assigned to the booking.
    public string MechanicUserId { get; set; } = string.Empty;

    // Display name of the mechanic associated with the booking or update.
    public string MechanicFullName { get; set; } = string.Empty;

    // Email address of the mechanic assigned to the work.
    public string MechanicEmail { get; set; } = string.Empty;

    // Identity user ID of the administrator who made the mechanic assignment.
    public string AssignedByAdminUserId { get; set; } = string.Empty;

    // UTC timestamp indicating when the mechanic assignment was created.
    public DateTimeOffset AssignedAt { get; set; }
}
