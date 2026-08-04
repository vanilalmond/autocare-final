using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.ServiceCentres;

// Purpose:
// Defines the API request contract used when activating or deactivating a service centre.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class UpdateServiceCentreStatusRequest
{
    // Indicates whether the represented account or catalogue record is available for current
    // operations.
    // Validation: The value is required.
    // This value may be omitted when the related information is unavailable or not applicable.
    [Required]
    public bool? IsActive { get; set; }
}
