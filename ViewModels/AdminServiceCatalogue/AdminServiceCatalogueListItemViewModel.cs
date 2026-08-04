using AutoCare.Models.Enums;

namespace AutoCare.ViewModels.AdminServiceCatalogue;

// Purpose:
// Defines the view-model contract used by AutoCare's admin service catalogue user interface
// to present or collect information related to admin service catalogue list item.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class AdminServiceCatalogueListItemViewModel
{
    // Purpose:
    // Stores the unique identifier for the related service type record.
    public Guid ServiceTypeId { get; init; }

    // Purpose:
    // Carries the service code value between the MVC controller and Razor view.
    public string ServiceCode { get; init; } = string.Empty;

    // Purpose:
    // Stores the name displayed to users or submitted as part of the workflow.
    public string Name { get; init; } = string.Empty;

    // Purpose:
    // Stores the description displayed to users or submitted as part of the workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public string? Description { get; init; }

    // Purpose:
    // Carries the category value between the MVC controller and Razor view.
    public ServiceCategory Category { get; init; }

    // Purpose:
    // Carries the estimated duration minutes value between the MVC controller and Razor view.
    public int EstimatedDurationMinutes { get; init; }

    // Purpose:
    // Carries the base price value between the MVC controller and Razor view.
    public decimal BasePrice { get; init; }

    // Purpose:
    // Indicates whether is active is true for the current record or page state.
    public bool IsActive { get; init; }

    // Purpose:
    // Carries the booking usage count value between the MVC controller and Razor view.
    public int BookingUsageCount { get; init; }

    // Purpose:
    // Stores the created at timestamp or date used to track this workflow.
    public DateTimeOffset CreatedAt { get; init; }

    // Purpose:
    // Stores the updated at timestamp or date used to track this workflow.
    public DateTimeOffset UpdatedAt { get; init; }
}
