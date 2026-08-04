using AutoCare.Common.Constants;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.AdminUsers;

// Purpose:
// Defines the view-model contract used by AutoCare's admin users user interface
// to present or collect information related to change user role.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class ChangeUserRoleViewModel
{
    // Purpose:
    // Stores the unique identifier for the related user record.
    // Validation: The submitted value must be supplied.
    [Required]
    public string UserId { get; set; } = string.Empty;

    // Purpose:
    // Stores the full name displayed to users or submitted as part of the workflow.
    public string FullName { get; set; } = string.Empty;

    // Purpose:
    // Carries the email value between the MVC controller and Razor view.
    public string Email { get; set; } = string.Empty;

    // Purpose:
    // Indicates whether is active is true for the current record or page state.
    public bool IsActive { get; set; }

    // Purpose:
    // Carries the current roles value between the MVC controller and Razor view.
    public IReadOnlyList<string> CurrentRoles { get; set; }
        = Array.Empty<string>();

    [Required]
    [RegularExpression(
        "^(CUSTOMER|ADMIN|MECHANIC|MANAGER)$",
        ErrorMessage =
            "Role must be CUSTOMER, ADMIN, MECHANIC, or MANAGER."
    )]
    // Purpose:
    // Carries the role value between the MVC controller and Razor view.
    [Display(Name = "New Role")]
    public string Role { get; set; } = AppRoles.Customer;
}
