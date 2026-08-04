using AutoCare.DTOs.ServiceCentres;
using AutoCare.Models;

namespace AutoCare.Services;

// Type overview:
// Maps service-centre and mechanic-assignment data into administrator-facing response DTOs.
public static class AdminServiceCentreResponseMapper
{
    // Purpose:
    // Maps internal application data into the to service centre response contract so callers
    // receive only the intended fields.
    //
    // Called by:
    // Controllers or services when internal entities must be converted into public response
    // DTOs.
    //
    // Inputs:
    // - serviceCentre: The service centre value required by this operation.
    //
    // Process:
    // 1. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A ServiceCentreResponse used by the calling workflow.
    //
    // Expected failure cases:
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    public static ServiceCentreResponse ToServiceCentreResponse(
        ServiceCentre serviceCentre
    )
    {
        // Step: Map the approved fields into the result contract returned to the caller.
        return new ServiceCentreResponse
        {
            ServiceCentreId = serviceCentre.ServiceCentreId,
            Name = serviceCentre.Name,
            AddressLine1 = serviceCentre.AddressLine1,
            AddressLine2 = serviceCentre.AddressLine2,
            City = serviceCentre.City,
            State = serviceCentre.State,
            PostalCode = serviceCentre.PostalCode,
            Country = serviceCentre.Country,
            ContactNumber = serviceCentre.ContactNumber,
            Email = serviceCentre.Email,
            OpeningTime = serviceCentre.OpeningTime,
            ClosingTime = serviceCentre.ClosingTime,
            IsActive = serviceCentre.IsActive,
            CreatedAt = serviceCentre.CreatedAt,
            UpdatedAt = serviceCentre.UpdatedAt
        };
    }

    // Purpose:
    // Maps internal application data into the to mechanic assignment response contract so
    // callers receive only the intended fields.
    //
    // Called by:
    // Controllers or services when internal entities must be converted into public response
    // DTOs.
    //
    // Inputs:
    // - assignment: The assignment value required by this operation.
    //
    // Process:
    // 1. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A ServiceCentreMechanicAssignmentResponse used by the calling workflow.
    //
    // Expected failure cases:
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    public static ServiceCentreMechanicAssignmentResponse
        ToMechanicAssignmentResponse(
            ServiceCentreMechanicAssignment assignment
        )
    {
        // Step: Map the approved fields into the result contract returned to the caller.
        return new ServiceCentreMechanicAssignmentResponse
        {
            ServiceCentreMechanicAssignmentId =
                assignment.ServiceCentreMechanicAssignmentId,
            ServiceCentreId = assignment.ServiceCentreId,
            ServiceCentreName = assignment.ServiceCentre.Name,
            MechanicUserId = assignment.MechanicUserId,
            MechanicFullName = assignment.MechanicUser.FullName,
            MechanicEmail = assignment.MechanicUser.Email ?? string.Empty,
            AssignedByAdminUserId = assignment.AssignedByAdminUserId,
            AssignedAt = assignment.AssignedAt
        };
    }

    // Purpose:
    // Maps internal application data into the to mechanic candidate response contract so
    // callers receive only the intended fields.
    //
    // Called by:
    // Controllers or services when internal entities must be converted into public response
    // DTOs.
    //
    // Inputs:
    // - mechanic: The Identity user whose account or response data is being processed.
    //
    // Process:
    // 1. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A ServiceCentreMechanicCandidateResponse used by the calling workflow.
    //
    // Expected failure cases:
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    public static ServiceCentreMechanicCandidateResponse
        ToMechanicCandidateResponse(ApplicationUser mechanic)
    {
        // Step: Map the approved fields into the result contract returned to the caller.
        return new ServiceCentreMechanicCandidateResponse
        {
            MechanicUserId = mechanic.Id,
            MechanicFullName = mechanic.FullName,
            MechanicEmail = mechanic.Email ?? string.Empty
        };
    }
}
