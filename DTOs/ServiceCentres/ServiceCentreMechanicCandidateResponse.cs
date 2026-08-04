namespace AutoCare.DTOs.ServiceCentres;

// Purpose:
// Defines the public response contract for a mechanic who may be assigned to a service centre.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class ServiceCentreMechanicCandidateResponse
{
    // Identity user ID of the mechanic selected or assigned to the booking.
    public string MechanicUserId { get; set; } = string.Empty;

    // Display name of the mechanic associated with the booking or update.
    public string MechanicFullName { get; set; } = string.Empty;

    // Email address of the mechanic assigned to the work.
    public string MechanicEmail { get; set; } = string.Empty;
}
