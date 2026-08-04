using AutoCare.Models;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.ViewModels.AdminInvoicePayments;

// Purpose:
// Defines the view-model contract used by AutoCare's admin invoice payments user interface
// to present or collect information related to fail test payment.
//
// Developer guidance:
// This type sits between MVC controllers and Razor views. Controllers populate or validate
// these properties, while views use them to render data and submit user input. Keep this
// contract focused on presentation needs; database access and business rules belong in services.
public class FailTestPaymentViewModel
{
    // Purpose:
    // Stores the unique identifier for the related payment transaction record.
    // Validation: The submitted value must be supplied.
    [Required]
    public Guid PaymentTransactionId { get; set; }

    // Purpose:
    // Carries the payment value between the MVC controller and Razor view.
    [BindNever]
    [ValidateNever]
    public PaymentTransaction Payment { get; set; } = null!;

    // Purpose:
    // Carries the failure code value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [StringLength(100)]
    [Display(Name = "Failure Code")]
    public string? FailureCode { get; set; }

    // Purpose:
    // Carries the failure message value between the MVC controller and Razor view.
    // This value is optional and may be null when the information is unavailable or not applicable.
    // Validation: The submitted value has a bounded length.
    [StringLength(500)]
    [Display(Name = "Failure Message")]
    public string? FailureMessage { get; set; }
}
