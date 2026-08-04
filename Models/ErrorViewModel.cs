namespace AutoCare.Models;

// Purpose:
// Represents the error domain entity stored or referenced by AutoCare workflows.
//
// Developer guidance:
// Entity Framework uses this type to map application state to PostgreSQL. Scalar properties
// hold persisted values, foreign-key properties identify related records, and navigation
// properties expose connected entities. Business operations should normally update this model
// through a service rather than directly from a controller or Razor view.
public class ErrorViewModel
{
    // Purpose:
    // Stores the unique identifier for the related request record.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? RequestId { get; init; }

    // Purpose:
    // Carries the status code value between the MVC controller and Razor view.
    public int StatusCode { get; init; }

    // Purpose:
    // Stores the title displayed to users or submitted as part of the workflow.
    public string Title { get; init; } = "Request error";

    // Purpose:
    // Contains the user-facing message shown when additional guidance is required.
    public string Message { get; init; } =
        "The request could not be completed.";

    // Purpose:
    // Carries the original path value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? OriginalPath { get; init; }

    // Purpose:
    // Stores the unique identifier for the related show request record.
    public bool ShowRequestId =>
        !string.IsNullOrWhiteSpace(RequestId);
}
