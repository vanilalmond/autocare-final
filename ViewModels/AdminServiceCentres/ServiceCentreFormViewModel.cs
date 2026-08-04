using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.AdminServiceCentres;

// Purpose:
// Defines the view-model contract used by AutoCare's admin service centres user interface
// to present or collect information related to service centre form.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class ServiceCentreFormViewModel
{
    // Purpose:
    // Stores the unique identifier for the related service centre record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public Guid? ServiceCentreId { get; set; }

    // Purpose:
    // Stores the name displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(120, MinimumLength = 2)]
    [Display(Name = "Service Centre Name")]
    public string Name { get; set; } = string.Empty;

    // Purpose:
    // Carries the address line1 value between the MVC controller and Razor view.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(150, MinimumLength = 2)]
    [Display(Name = "Address Line 1")]
    public string AddressLine1 { get; set; } = string.Empty;

    // Purpose:
    // Carries the address line2 value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [StringLength(150)]
    [Display(Name = "Address Line 2")]
    public string? AddressLine2 { get; set; }

    // Purpose:
    // Carries the city value between the MVC controller and Razor view.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(80, MinimumLength = 2)]
    public string City { get; set; } = string.Empty;

    // Purpose:
    // Carries the state value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [StringLength(80)]
    public string? State { get; set; }

    // Purpose:
    // Carries the postal code value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [StringLength(20)]
    [Display(Name = "Postal Code")]
    public string? PostalCode { get; set; }

    // Purpose:
    // Carries the country value between the MVC controller and Razor view.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(80, MinimumLength = 2)]
    public string Country { get; set; } = "Malaysia";

    // Purpose:
    // Carries the contact number value between the MVC controller and Razor view.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(30, MinimumLength = 3)]
    [Display(Name = "Contact Number")]
    public string ContactNumber { get; set; } = string.Empty;

    // Purpose:
    // Carries the email value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length, must use a valid email-address format.
    [EmailAddress]
    [StringLength(256)]
    [Display(Name = "Centre Email")]
    public string? Email { get; set; }

    // Purpose:
    // Stores the opening time timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value must be supplied.
    [Required]
    [DataType(DataType.Time)]
    [Display(Name = "Opening Time")]
    public TimeOnly? OpeningTime { get; set; } = new TimeOnly(8, 0);

    // Purpose:
    // Stores the closing time timestamp or date used to track this workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value must be supplied.
    [Required]
    [DataType(DataType.Time)]
    [Display(Name = "Closing Time")]
    public TimeOnly? ClosingTime { get; set; } = new TimeOnly(18, 0);

    // Purpose:
    // Indicates whether is active is true for the current record or page state.
    public bool IsActive { get; set; } = true;

    // Purpose:
    // Indicates whether is edit is true for the current record or page state.
    // The value is computed from other properties so the controller and view can share
    // the same presentation rule without duplicating the condition.
    public bool IsEdit => ServiceCentreId.HasValue;
}
