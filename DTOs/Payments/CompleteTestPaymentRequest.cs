using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.Payments;

// Purpose:
// Defines the API request contract used when simulating successful completion of a test payment attempt.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class CompleteTestPaymentRequest
{
    // Optional. A unique TEST- reference is generated when omitted.
    // Transaction reference assigned by the payment provider.
    // Validation: Length cannot exceed 120 characters.
    // This value may be omitted when the related information is unavailable or not applicable.
    [StringLength(120)]
    public string? ProviderPaymentReference { get; set; }
}
