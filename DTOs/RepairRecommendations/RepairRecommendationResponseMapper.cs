using AutoCare.Models;

namespace AutoCare.DTOs.RepairRecommendations;

// Purpose:
// Converts additional-repair recommendation domain entities into the response
// DTOs returned by the API.
//
// This mapper keeps navigation properties, persistence details, and internal
// implementation state out of the public contract. The calling query should
// load the related booking, vehicle, mechanic, items, parts, and reservation
// data before mapping so the response can be created without extra queries.
public static class RepairRecommendationResponseMapper
{
    // Purpose:
    // Builds the complete public API response for one additional-repair
    // recommendation.
    //
    // Input:
    // - recommendation: Domain entity containing the recommendation and its
    //   already-loaded booking, vehicle, mechanic, item, part, and reservation
    //   relationships.
    //
    // Process:
    // 1. Copies recommendation identity, booking context, mechanic information,
    //    customer-decision state, estimated amount, and audit timestamps.
    // 2. Uses safe display fallbacks when optional navigation data is absent.
    // 3. Orders child items by creation time for a stable frontend display.
    // 4. Converts each child entity through ToItemResponse.
    //
    // Returns:
    // A RepairRecommendationResponse ready for JSON serialization.
    public static RepairRecommendationResponse ToResponse(
        AdditionalRepairRecommendation recommendation
    )
    {
        // Create a separate DTO rather than returning the Entity Framework
        // entity graph directly to the API client.
        return new RepairRecommendationResponse
        {
            AdditionalRepairRecommendationId =
                recommendation.AdditionalRepairRecommendationId,
            BookingId = recommendation.BookingId,
            // Use null-safe navigation because related booking, vehicle, or
            // mechanic information may not have been loaded by every caller.
            BookingReference =
                recommendation.Booking?.BookingReference ?? string.Empty,
            VehicleRegistrationNumber =
                recommendation.Booking?.Vehicle?.RegistrationNumber ??
                string.Empty,
            MechanicFullName =
                recommendation.CreatedByMechanicUser?.FullName ??
                string.Empty,
            // Copy the recommendation content, decision state, estimate, and
            // audit timestamps required by customer and mechanic interfaces.
            Title = recommendation.Title,
            MechanicNotes = recommendation.MechanicNotes,
            Status = recommendation.Status,
            CustomerDecisionNotes = recommendation.CustomerDecisionNotes,
            CustomerRespondedAt = recommendation.CustomerRespondedAt,
            EstimatedTotalAmount = recommendation.EstimatedTotalAmount,
            CreatedAt = recommendation.CreatedAt,
            UpdatedAt = recommendation.UpdatedAt,
            // Return child items in creation order so repeated API calls
            // produce a predictable display sequence.
            Items = recommendation.Items
                .OrderBy(item => item.CreatedAt)
                .Select(ToItemResponse)
                .ToList()
        };
    }

    // Purpose:
    // Converts one recommended service or part entity into its public item DTO.
    //
    // Input:
    // - item: Recommendation item whose optional part and stock-reservation
    //   navigation properties may be loaded when the item represents inventory.
    //
    // Process:
    // Copies the item identity, type, description, quantity, estimate, optional
    // part details, and optional reservation state. Nullable values remain null
    // for labour-only items or items without a stock reservation.
    //
    // Returns:
    // A RepairRecommendationItemResponse for the parent recommendation.
    private static RepairRecommendationItemResponse ToItemResponse(
        AdditionalRepairRecommendationItem item
    )
    {
        // Map only fields intended for API consumers and use null-safe access
        // for optional part and reservation relationships.
        return new RepairRecommendationItemResponse
        {
            AdditionalRepairRecommendationItemId =
                item.AdditionalRepairRecommendationItemId,
            ItemType = item.ItemType,
            PartId = item.PartId,
            PartNumber = item.Part?.PartNumber,
            PartName = item.Part?.Name,
            Description = item.Description,
            Quantity = item.Quantity,
            UnitEstimatedPrice = item.UnitEstimatedPrice,
            EstimatedLineTotal = item.EstimatedLineTotal,
            ServiceCentreInventoryId =
                item.PartReservation?.ServiceCentreInventoryId,
            QuantityReserved = item.PartReservation?.QuantityReserved,
            ReservationStatus = item.PartReservation?.Status
        };
    }
}
