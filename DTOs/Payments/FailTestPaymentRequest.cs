using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.Payments;

// Purpose:
// Defines the API request contract used when simulating a failed test payment attempt.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class FailTestPaymentRequest
{
    // Machine-readable code describing why an operation failed.
    // Validation: Length cannot exceed 100 characters.
    // This value may be omitted when the related information is unavailable or not applicable.
    [StringLength(100)]
    public string? FailureCode { get; set; }

    // User-safe explanation of the failure returned to the client.
    // Validation: Length cannot exceed 500 characters.
    // This value may be omitted when the related information is unavailable or not applicable.
    [StringLength(500)]
    public string? FailureMessage { get; set; }
}
