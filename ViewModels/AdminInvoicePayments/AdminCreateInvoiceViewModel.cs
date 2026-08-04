using AutoCare.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.AdminInvoicePayments;

// Purpose:
// Defines the view-model contract used by AutoCare's admin invoice payments user interface
// to present or collect information related to admin create invoice.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class AdminCreateInvoiceViewModel
{
    // Purpose:
    // Stores the unique identifier for the related booking record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid BookingId { get; set; }

    // Purpose:
    // Carries the booking value between the MVC controller and Razor view.
    [BindNever]
    [ValidateNever]
    public ServiceBooking Booking { get; set; } = null!;

    // Purpose:
    // Carries the currency code value between the MVC controller and Razor view.
    // Validation: The submitted value must be supplied, has a bounded length.
    [Required]
    [StringLength(3, MinimumLength = 3)]
    [Display(Name = "Currency")]
    public string CurrencyCode { get; set; } = "MYR";

    // Purpose:
    // Carries the tax amount value between the MVC controller and Razor view.
    // Validation: The submitted value must remain within the configured numeric range.
    [Range(typeof(decimal), "0", "999999.99")]
    [Display(Name = "Tax Amount")]
    public decimal TaxAmount { get; set; }

    // Purpose:
    // Stores the notes displayed to users or submitted as part of the workflow.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [StringLength(500)]
    [Display(Name = "Invoice Notes")]
    public string? Notes { get; set; }

    // Purpose:
    // Carries the subtotal value between the MVC controller and Razor view.
    public decimal Subtotal =>
        Booking?.BookingServiceItems?.Sum(
            item => item.BasePriceAtBooking
        ) ?? 0m;

    // Purpose:
    // Stores the calculated total amount used for summaries, paging, or financial display.
    public decimal TotalAmount => Subtotal + TaxAmount;
}
