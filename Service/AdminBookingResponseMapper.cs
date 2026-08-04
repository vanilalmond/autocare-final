using AutoCare.DTOs.AdminBookings;
using AutoCare.DTOs.Bookings;
using AutoCare.Models;

namespace AutoCare.Services;

// Type overview:
// Converts booking entities and related records into administrator-facing booking response
// DTOs without exposing persistence-only details.
public static class AdminBookingResponseMapper
{
    // Purpose:
    // Maps a media asset entity into the response contract exposed to callers.
    //
    // Called by:
    // Controllers or services when internal entities must be converted into public response
    // DTOs.
    //
    // Inputs:
    // - booking: The booking entity being mapped, validated, or changed.
    //
    // Process:
    // 1. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A AdminBookingResponse used by the calling workflow.
    //
    // Expected failure cases:
    // - The current entity state does not permit the requested transition or another workflow
    // still depends on the record.
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    public static AdminBookingResponse ToResponse(
        ServiceBooking booking
    )
    {
        var latestPendingRescheduleRequest = booking.RescheduleRequests
            .Where(request =>
                request.Status ==
                AutoCare.Models.Enums.BookingRescheduleRequestStatus.Pending
            )
            .OrderByDescending(request => request.UpdatedAt)
            .ThenByDescending(request => request.CreatedAt)
            .FirstOrDefault();

        var services = booking.BookingServiceItems
            .OrderBy(item => item.ServiceNameSnapshot)
            .Select(item => new BookingServiceItemResponse
            {
                BookingServiceItemId = item.BookingServiceItemId,
                ServiceTypeId = item.ServiceTypeId,
                ServiceCode = item.ServiceCodeSnapshot,
                ServiceName = item.ServiceNameSnapshot,
                BasePrice = item.BasePriceAtBooking,
                EstimatedDurationMinutes =
                    item.EstimatedDurationMinutesAtBooking
            })
            .ToList();

        // Step: Map the approved fields into the result contract returned to the caller.
        return new AdminBookingResponse
        {
            BookingId = booking.BookingId,
            BookingReference = booking.BookingReference,

            CustomerUserId = booking.CustomerUserId,
            CustomerFullName = booking.CustomerUser?.FullName ?? string.Empty,
            CustomerEmail = booking.CustomerUser?.Email ?? string.Empty,

            VehicleId = booking.VehicleId,
            VehicleRegistrationNumber =
                booking.Vehicle?.RegistrationNumber ?? string.Empty,

            ServiceCentreId = booking.ServiceCentreId,
            ServiceCentreName = booking.ServiceCentre?.Name,
            ServiceCentreCity = booking.ServiceCentre?.City,
            ServiceCentreAddress = BuildServiceCentreAddress(
                booking.ServiceCentre
            ),

            RequestedAppointmentAt =
                booking.RequestedAppointmentAt,

            ScheduledAppointmentAt =
                booking.ScheduledAppointmentAt,

            PendingRescheduleRequestId =
                latestPendingRescheduleRequest?.BookingRescheduleRequestId,

            PendingRescheduleAppointmentAt =
                latestPendingRescheduleRequest?.RequestedAppointmentAt,

            PendingRescheduleReason =
                latestPendingRescheduleRequest?.CustomerReason,

            Status = booking.Status,
            CustomerNotes = booking.CustomerNotes,
            AdminNotes = booking.AdminNotes,
            CancellationReason = booking.CancellationReason,
            RejectionReason = booking.RejectionReason,

            MechanicUserId = booking.Assignment?.MechanicUserId,
            MechanicFullName =
                booking.Assignment?.MechanicUser?.FullName,

            AssignmentNotes = booking.Assignment?.AssignmentNotes,
            AssignedAt = booking.Assignment?.AssignedAt,

            TotalEstimatedPrice = services.Sum(
                service => service.BasePrice
            ),

            TotalEstimatedDurationMinutes = services.Sum(
                service => service.EstimatedDurationMinutes
            ),

            CreatedAt = booking.CreatedAt,
            Services = services
        };
    }

    // Purpose:
    // Builds the service centre address value required by the caller.
    //
    // Called by:
    // Other methods inside AdminBookingResponseMapper; this helper is not exposed directly to
    // controllers.
    //
    // Inputs:
    // - serviceCentre: The service centre value required by this operation.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 4. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A string? used by the calling workflow.
    // - Null may indicate that the requested record was not found within the required
    // ownership or status scope.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    private static string? BuildServiceCentreAddress(
        ServiceCentre? serviceCentre
    )
    {
        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (serviceCentre is null)
        {
            return null;
        }

        var addressParts = new[]
        {
            serviceCentre.AddressLine1,
            serviceCentre.AddressLine2,
            serviceCentre.PostalCode,
            serviceCentre.City,
            serviceCentre.State,
            serviceCentre.Country
        }
        .Where(value => !string.IsNullOrWhiteSpace(value))
        .Select(value => value!.Trim());

        return string.Join(", ", addressParts);
    }
}
