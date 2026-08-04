using AutoCare.Models;

namespace AutoCare.ViewModels.AdminInventory;

// Purpose:
// Defines the view-model contract used by AutoCare's admin inventory user interface
// to present or collect information related to service centre inventory.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class ServiceCentreInventoryViewModel
{
    // Purpose:
    // Carries the service centre value between the MVC controller and Razor view.
    public ServiceCentre ServiceCentre { get; init; } = null!;

    // Purpose:
    // Contains the service centres displayed or processed by the current page or operation.
    public IReadOnlyList<ServiceCentre> ServiceCentres { get; init; }
        = Array.Empty<ServiceCentre>();

    // Purpose:
    // Carries the inventory items value between the MVC controller and Razor view.
    public IReadOnlyList<ServiceCentreInventory> InventoryItems { get; init; }
        = Array.Empty<ServiceCentreInventory>();

    // Purpose:
    // Carries the low stock only value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public bool? LowStockOnly { get; init; }

    // Purpose:
    // Carries the part is active value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public bool? PartIsActive { get; init; }

    // Purpose:
    // Carries the page number value between the MVC controller and Razor view.
    public int PageNumber { get; init; }

    // Purpose:
    // Carries the page size value between the MVC controller and Razor view.
    public int PageSize { get; init; }

    // Purpose:
    // Stores the calculated total count used for summaries, paging, or financial display.
    public int TotalCount { get; init; }

    // Purpose:
    // Stores the calculated total pages used for summaries, paging, or financial display.
    public int TotalPages =>
        TotalCount == 0
            ? 1
            : (int)Math.Ceiling((double)TotalCount / PageSize);
}
