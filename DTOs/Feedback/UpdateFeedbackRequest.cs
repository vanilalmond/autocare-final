using System.ComponentModel.DataAnnotations;

namespace AutoCare.DTOs.Feedback;

// Purpose:
// Defines the API request contract used when editing feedback previously submitted for a completed service.
//
// ASP.NET Core model binding creates this object from the incoming JSON
// body. Data-annotation attributes perform basic shape and format checks
// before the controller action runs. Authorization, ownership, duplicate
// detection, state-transition rules, and database constraints must still
// be enforced by the controller and application service.
public class UpdateFeedbackRequest
{
    // Customer rating value for the completed service.
    // Validation: The value must remain between 1 and 5.
    [Range(1, 5)]
    public int Rating { get; set; }

    // Optional free-text comments supplied with the operation or feedback.
    // Validation: Length cannot exceed 1000 characters.
    [StringLength(1000)]
    public string? Comments { get; set; }
}
