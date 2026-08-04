using System.ComponentModel.DataAnnotations;

namespace AutoCare.Models;

// Purpose:
// Represents the service centre mechanic assignment domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class ServiceCentreMechanicAssignment
{
    // Purpose:
    // Stores the unique identifier for the related service centre mechanic assignment record.
    [Key]
    public Guid ServiceCentreMechanicAssignmentId { get; set; }
        = Guid.NewGuid();

    // Purpose:
    // Stores the unique identifier for the related service centre record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid ServiceCentreId { get; set; }

    // Purpose:
    // Stores the service centre value used by the service centre mechanic assignment contract.
    public ServiceCentre ServiceCentre { get; set; } = null!;

    // Purpose:
    // Stores the unique identifier for the related mechanic user record.
    // Validation: The submitted value must be supplied.
    [Required]
    public string MechanicUserId { get; set; } = string.Empty;

    // Purpose:
    // Stores the mechanic user value used by the service centre mechanic assignment contract.
    public ApplicationUser MechanicUser { get; set; } = null!;

    // Purpose:
    // Stores the unique identifier for the related assigned by admin user record.
    // Validation: The submitted value must be supplied.
    [Required]
    public string AssignedByAdminUserId { get; set; } = string.Empty;

    // Purpose:
    // Stores the assigned by admin user value used by the service centre mechanic assignment contract.
    public ApplicationUser AssignedByAdminUser { get; set; } = null!;

    // Purpose:
    // Stores the assigned at timestamp or date used to track this workflow.
    public DateTimeOffset AssignedAt { get; set; }
        = DateTimeOffset.UtcNow;
}
