using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.RescheduleRequests;

// Purpose:
// Defines the API request contract used when approving or rejecting a customer reschedule request.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class AdminRescheduleDecisionRequest
{
    // Optional notes recorded by the administrator when deciding the request.
    // Validation: Length cannot exceed 500 characters.
    [StringLength(500)]
    public string? AdminDecisionNotes { get; set; }
}
