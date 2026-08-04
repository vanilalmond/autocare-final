using AutoCare.Models;
using AutoCare.Models.Enums;

namespace AutoCare.ViewModels.AdminInventory;

// Purpose:
// Defines the view-model contract used by AutoCare's admin inventory user interface
// to present or collect information related to inventory transactions.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class InventoryTransactionsViewModel
{
    // Purpose:
    // Carries the inventory value between the MVC controller and Razor view.
    public ServiceCentreInventory Inventory { get; init; } = null!;

    // Purpose:
    // Carries the transactions value between the MVC controller and Razor view.
    public IReadOnlyList<InventoryTransaction> Transactions { get; init; }
        = Array.Empty<InventoryTransaction>();

    // Purpose:
    // Stores the selected transaction type chosen by the user in the current form.
    // This value is optional and may be null when the information is unavailable or not applicable.
    public InventoryTransactionType? SelectedTransactionType { get; init; }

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
