using AutoCare.Models;
using AutoCare.Models.Enums;

namespace AutoCare.ViewModels.RepairRecommendations;

// Purpose:
// Defines the view-model contract used by AutoCare's repair recommendations user interface
// to present or collect information related to customer repair recommendation details.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class CustomerRepairRecommendationDetailsViewModel
{
    // Purpose:
    // Carries the recommendation value between the MVC controller and Razor view.
    public AdditionalRepairRecommendation Recommendation { get; init; } = null!;

    // Purpose:
    // Indicates whether can decide is true for the current record or page state.
    // The value is computed from other properties so the controller and view can share
    // the same presentation rule without duplicating the condition.
    public bool CanDecide =>
        Recommendation.Status ==
        AdditionalRepairRecommendationStatus.PendingCustomerApproval;
}
