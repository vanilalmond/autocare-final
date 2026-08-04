using AutoCare.DTOs.RepairRecommendations;
using AutoCare.Models.Enums;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.Mechanic;

// Purpose:
// Defines the view-model contract used by AutoCare's mechanic user interface
// to present or collect information related to create mechanic repair recommendation.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CreateMechanicRepairRecommendationViewModel
{
    // Purpose:
    // Stores the unique identifier for the related booking record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid BookingId { get; set; }

    // Purpose:
    // Carries the booking reference value between the MVC controller and Razor view.
    [ValidateNever]
    public string BookingReference { get; set; } = string.Empty;

    // Purpose:
    // Carries the vehicle registration number value between the MVC controller and Razor view.
    [ValidateNever]
    public string VehicleRegistrationNumber { get; set; } = string.Empty;

    // Purpose:
    // Stores the title displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(150, MinimumLength = 2)]
    [Display(Name = "Recommendation Title")]
    public string Title { get; set; } = string.Empty;

    // Purpose:
    // Carries the mechanic notes value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [StringLength(1000)]
    [Display(Name = "Mechanic Notes")]
    public string? MechanicNotes { get; set; }

    // Purpose:
    // Contains the items displayed or processed by the current page or operation.
    [MinLength(1, ErrorMessage = "Add at least one repair item.")]
    public List<MechanicRepairRecommendationItemViewModel> Items { get; set; }
        = new();

    [ValidateNever]
    public IReadOnlyList<AvailableServiceCentrePartResponse> AvailableParts
    {
        get;
        set;
    } = Array.Empty<AvailableServiceCentrePartResponse>();

    // Purpose:
    // Maps internal data into the to request representation expected by the caller.
    //
    // Called by:
    // A controller, service, or helper calls this method before returning or forwarding data.
    //
    // Process:
    // It copies only the required fields and keeps persistence or infrastructure details outside the public contract.
    //
    // Returns:
    // It returns the newly constructed mapped value.
    public CreateRepairRecommendationRequest ToRequest()
    {
        return new CreateRepairRecommendationRequest
        {
            Title = Title,
            MechanicNotes = MechanicNotes,
            Items = Items.Select(item => new CreateRepairRecommendationItemRequest
            {
                ItemType = item.ItemType,
                PartId = item.ItemType == AdditionalRepairItemType.Part
                    ? item.PartId
                    : null,
                Description = item.Description,
                Quantity = item.Quantity,
                UnitEstimatedPrice = item.UnitEstimatedPrice
            }).ToList()
        };
    }
}

// Purpose:
// Defines the view-model contract used by AutoCare's mechanic user interface
// to present or collect information related to mechanic repair recommendation item.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class MechanicRepairRecommendationItemViewModel
{
    // Purpose:
    // Carries the item type value between the MVC controller and Razor view.
    public AdditionalRepairItemType ItemType { get; set; }
        = AdditionalRepairItemType.Labour;

    // Purpose:
    // Stores the unique identifier for the related part record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    [Display(Name = "Catalogue Part")]
    public Guid? PartId { get; set; }

    // Purpose:
    // Stores the description displayed to users or submitted as part of the workflow.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Description { get; set; } = string.Empty;

    // Purpose:
    // Carries the quantity value between the MVC controller and Razor view.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(typeof(decimal), "0.01", "99999")]
    public decimal Quantity { get; set; } = 1m;

    // Purpose:
    // Carries the unit estimated price value between the MVC controller and Razor view.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(typeof(decimal), "0", "999999")]
    [Display(Name = "Estimated Unit Price (RM)")]
    public decimal UnitEstimatedPrice { get; set; }
}
