using AutoCare.Models;
using AutoCare.Models.Enums;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.RepairRecommendations;

// Purpose:
// Defines the view-model contract used by AutoCare's repair recommendations user interface
// to present or collect information related to customer repair decision.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CustomerRepairDecisionViewModel
{
    // Purpose:
    // Stores the unique identifier for the related recommendation record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid RecommendationId { get; set; }

    [Required]
    [RegularExpression(
        "^(APPROVE|REJECT)$",
        ErrorMessage = "Decision must be APPROVE or REJECT."
    )]
    // Purpose:
    // Carries the decision value between the MVC controller and Razor view.
    public string Decision { get; set; } = string.Empty;

    // Purpose:
    // Carries the booking reference value between the MVC controller and Razor view.
    public string BookingReference { get; set; } = string.Empty;

    // Purpose:
    // Carries the vehicle registration number value between the MVC controller and Razor view.
    public string VehicleRegistrationNumber { get; set; } = string.Empty;

    // Purpose:
    // Stores the mechanic full name displayed to users or submitted as part of the workflow.
    public string MechanicFullName { get; set; } = string.Empty;

    // Purpose:
    // Stores the title displayed to users or submitted as part of the workflow.
    public string Title { get; set; } = string.Empty;

    // Purpose:
    // Carries the mechanic notes value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? MechanicNotes { get; set; }

    // Purpose:
    // Carries the estimated total amount value between the MVC controller and Razor view.
    public decimal EstimatedTotalAmount { get; set; }

    // Purpose:
    // Contains the items displayed or processed by the current page or operation.
    public IReadOnlyList<CustomerRepairDecisionItemViewModel> Items { get; set; }
        = Array.Empty<CustomerRepairDecisionItemViewModel>();

    // Purpose:
    // Stores the notes displayed to users or submitted as part of the workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [StringLength(500)]
    [Display(Name = "Decision Notes")]
    public string? Notes { get; set; }

    // Purpose:
    // Indicates whether is approval is true for the current record or page state.
    // The value is computed from other properties so the controller and view can share
    // the same presentation rule without duplicating the condition.
    public bool IsApproval =>
        string.Equals(Decision, "APPROVE", StringComparison.OrdinalIgnoreCase);

    // Purpose:
    // Indicates whether is rejection is true for the current record or page state.
    // The value is computed from other properties so the controller and view can share
    // the same presentation rule without duplicating the condition.
    public bool IsRejection =>
        string.Equals(Decision, "REJECT", StringComparison.OrdinalIgnoreCase);

    // Purpose:
    // Performs the from recommendation operation required by CustomerRepairDecisionViewModel.
    //
    // Called by:
    // The surrounding AutoCare workflow calls this method when this operation is required.
    //
    // Inputs:
    // - recommendation: Supplies the recommendation value required by this operation.
    // - decision: Supplies the decision value required by this operation.
    //
    // Process:
    // It processes the supplied values according to the local validation and business rules.
    //
    // Returns:
    // It returns the method's declared result and surfaces expected failures through its existing contract.
    public static CustomerRepairDecisionViewModel FromRecommendation(
        AdditionalRepairRecommendation recommendation,
        string decision
    )
    {
        return new CustomerRepairDecisionViewModel
        {
            RecommendationId =
                recommendation.AdditionalRepairRecommendationId,

            Decision = decision.Trim().ToUpperInvariant(),

            BookingReference =
                recommendation.Booking?.BookingReference ?? string.Empty,

            VehicleRegistrationNumber =
                recommendation.Booking?.Vehicle?.RegistrationNumber ??
                string.Empty,

            MechanicFullName =
                recommendation.CreatedByMechanicUser?.FullName ?? string.Empty,

            Title = recommendation.Title,

            MechanicNotes = recommendation.MechanicNotes,

            EstimatedTotalAmount = recommendation.EstimatedTotalAmount,

            Items = recommendation.Items
                .OrderBy(item => item.CreatedAt)
                .Select(item => new CustomerRepairDecisionItemViewModel
                {
                    ItemType = item.ItemType,
                    Description = item.Description,
                    Quantity = item.Quantity,
                    UnitEstimatedPrice = item.UnitEstimatedPrice,
                    EstimatedLineTotal = item.EstimatedLineTotal
                })
                .ToList()
        };
    }
}

// Purpose:
// Defines the view-model contract used by AutoCare's repair recommendations user interface
// to present or collect information related to customer repair decision item.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CustomerRepairDecisionItemViewModel
{
    // Purpose:
    // Carries the item type value between the MVC controller and Razor view.
    public AdditionalRepairItemType ItemType { get; set; }

    // Purpose:
    // Stores the description displayed to users or submitted as part of the workflow.
    public string Description { get; set; } = string.Empty;

    // Purpose:
    // Carries the quantity value between the MVC controller and Razor view.
    public decimal Quantity { get; set; }

    // Purpose:
    // Carries the unit estimated price value between the MVC controller and Razor view.
    public decimal UnitEstimatedPrice { get; set; }

    // Purpose:
    // Carries the estimated line total value between the MVC controller and Razor view.
    public decimal EstimatedLineTotal { get; set; }
}
