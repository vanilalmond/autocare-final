using AutoCare.Common.Constants;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.AdminUsers;

// Purpose:
// Defines the view-model contract used by AutoCare's admin users user interface
// to present or collect information related to create staff user.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CreateStaffUserViewModel
{
    // Purpose:
    // Stores the full name displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(150, MinimumLength = 2)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    // Purpose:
    // Carries the email value between the MVC controller and Razor view.
    // Validation: The submitted value must be supplied, has a bounded length, must use a valid email-address format.
    [Required]
    [EmailAddress]
    [StringLength(256)]
    public string Email { get; set; } = string.Empty;

    [Required]
    [StringLength(
        100,
        MinimumLength = 8,
        ErrorMessage = "Password must be at least 8 characters."
    )]
    // Purpose:
    // Carries the password value between the MVC controller and Razor view.
    [DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    // Purpose:
    // Carries the confirm password value between the MVC controller and Razor view.
    // Validation: The submitted value must be supplied, must match the related confirmation field.
    [Required]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match.")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm Password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required]
    [RegularExpression(
        "^(MECHANIC|MANAGER)$",
        ErrorMessage = "Role must be MECHANIC or MANAGER."
    )]
    // Purpose:
    // Carries the role value between the MVC controller and Razor view.
    [Display(Name = "Staff Role")]
    public string Role { get; set; } = AppRoles.Mechanic;
}
