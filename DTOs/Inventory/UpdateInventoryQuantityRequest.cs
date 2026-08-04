using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.Inventory;

// Purpose:
// Defines the API request contract used when replacing the recorded stock quantity for a service-centre part.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class UpdateInventoryQuantityRequest
{
    // Physical quantity currently recorded at the service centre.
    // Validation: The value must fall within the configured numeric range.
    [Range(0, int.MaxValue)]
    public int QuantityInStock { get; set; }
}
