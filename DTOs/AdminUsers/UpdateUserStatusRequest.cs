namespace AutoCare.DTOs.AdminUsers;

// Purpose:
// Defines the API request contract used when activating or deactivating a user account.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class UpdateUserStatusRequest
{
    // Indicates whether the represented account or catalogue record is available for current
    // operations.
    public bool IsActive { get; set; }
}
