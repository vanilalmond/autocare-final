using AutoCare.Models.Enums;

namespace AutoCare.DTOs.RepairRecommendations;

// Purpose:
// Defines the public response contract for an additional-repair recommendation.
//
// Controllers, services, or mapping helpers populate this DTO after the
// requested business operation succeeds. Keeping this contract separate
// from Entity Framework entities prevents navigation properties and other
// internal persistence details from being serialized to API clients.
public class RepairRecommendationResponse
{
    // Unique identifier of the parent additional-repair recommendation.
    public Guid AdditionalRepairRecommendationId { get; set; }

    // Unique identifier of the booking associated with this contract.
    public Guid BookingId { get; set; }

    // Human-readable booking reference displayed to users and support staff.
    public string BookingReference { get; set; } = string.Empty;

    // Registration number of the vehicle associated with the booking.
    public string VehicleRegistrationNumber { get; set; } = string.Empty;

    // Display name of the mechanic associated with the booking or update.
    public string MechanicFullName { get; set; } = string.Empty;

    // Short user-facing title of the reminder, recommendation, or notification.
    public string Title { get; set; } = string.Empty;

    // Technical explanation or recommendation supplied by the mechanic.
    // This value may be omitted when the related information is unavailable or not applicable.
    public string? MechanicNotes { get; set; }

    // Current lifecycle status of the represented record.
    public AdditionalRepairRecommendationStatus Status { get; set; }

    // Optional explanation supplied by the customer with the repair decision.
    public string? CustomerDecisionNotes { get; set; }

    // UTC timestamp indicating when the customer accepted or declined the recommendation.
    public DateTimeOffset? CustomerRespondedAt { get; set; }

    // Combined estimated amount of every item in the recommendation.
    public decimal EstimatedTotalAmount { get; set; }

    // UTC timestamp indicating when the represented record was created.
    public DateTimeOffset CreatedAt { get; set; }

    // UTC timestamp indicating when the represented record was last modified.
    public DateTimeOffset UpdatedAt { get; set; }

    // Collection of child items included in the parent response or request.
    public List<RepairRecommendationItemResponse> Items { get; set; }
        = new List<RepairRecommendationItemResponse>();
}
