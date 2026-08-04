using AutoCare.Common.Constants;
using AutoCare.DTOs.Payments;
using AutoCare.Models.Enums;
using AutoCare.Services;
using AutoCare.ViewModels.CustomerInvoices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

namespace AutoCare.Controllers;

// This MVC controller provides customer invoice and payment pages. It coordinates invoice review, payment attempts, and payment history.
// Access is intended for Customer users where authorization is declared. The controller keeps HTTP and view concerns here while delegating reusable business rules to services or carefully scoped Entity Framework queries.
// Actions return views, redirects, challenges, or not-found results without exposing internal database details.
[Authorize(Roles = AppRoles.Customer)]
public class CustomerInvoicesController : Controller
{
    private readonly ICustomerInvoicePaymentService
        _customerInvoicePaymentService;

    // Purpose:
    // Creates the controller and stores the dependencies required to serve its invoice review, payment attempts, and payment history actions.
    //
    // Used by:
    // ASP.NET Core dependency injection when the MVC controller is instantiated.
    //
    // Inputs:
    // - customerInvoicePaymentService (ICustomerInvoicePaymentService): The dependency supplied by ASP.NET Core dependency injection and retained for later controller actions.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    public CustomerInvoicesController(
        ICustomerInvoicePaymentService customerInvoicePaymentService
    )
    {
        _customerInvoicePaymentService =
            customerInvoicePaymentService;
    }

    // Purpose:
    // Displays the main invoice review, payment attempts, and payment history page, applying any available filters and pagination before rendering the view.
    //
    // Called by:
    // The GET MVC action for `/CustomerInvoices/Index` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Delegates business rules and persistence to the appropriate application service.
    // 3. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Requests without a usable authenticated user identity are challenged.
    [HttpGet]
    public async Task<IActionResult> Index()
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentCustomerUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var invoices = await _customerInvoicePaymentService
            .GetMyInvoicesAsync(
                customerUserId,
                HttpContext.RequestAborted
            );

        // Render the MVC view with the prepared model and any validation messages.
        return View(new CustomerInvoicesListViewModel
        {
            Invoices = invoices
        });
    }

    // Purpose:
    // Loads and displays the detailed record required by the invoice review, payment attempts, and payment history workflow.
    //
    // Called by:
    // The GET MVC action for `/CustomerInvoices/Details` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - invoiceId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    [HttpGet]
    public async Task<IActionResult> Details(Guid invoiceId)
    {
        var invoiceSummary = await GetInvoiceSummaryOrNullAsync(
            invoiceId
        );

        if (invoiceSummary is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(new CustomerInvoiceDetailsViewModel
        {
            InvoiceSummary = invoiceSummary
        });
    }

    // Purpose:
    // Supports the invoice review, payment attempts, and payment history workflow by performing the create payment attempt operation and returning a controller-appropriate result.
    //
    // Called by:
    // The GET MVC action for `/CustomerInvoices/CreatePaymentAttempt` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - invoiceId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    // 2. Stores a one-time success or error message for display after navigation.
    // 3. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    [HttpGet]
    public async Task<IActionResult> CreatePaymentAttempt(Guid invoiceId)
    {
        var invoiceSummary = await GetInvoiceSummaryOrNullAsync(
            invoiceId
        );

        if (invoiceSummary is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        if (invoiceSummary.Invoice.Status != InvoiceStatus.Issued)
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "Only issued invoices can have a payment attempt created.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(Details),
                new { invoiceId }
            );
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(BuildPaymentAttemptViewModel(invoiceSummary));
    }

    // Purpose:
    // Processes the submitted create payment attempt form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/CustomerInvoices/CreatePaymentAttempt` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (CreateCustomerPaymentAttemptViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Validates the submitted view model and redisplays the form when validation fails.
    // 3. Delegates business rules and persistence to the appropriate application service.
    // 4. Stores a one-time success or error message for display after navigation.
    // 5. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    // - Requests without a usable authenticated user identity are challenged.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreatePaymentAttempt(
        CreateCustomerPaymentAttemptViewModel input
    )
    {
        var invoiceSummary = await GetInvoiceSummaryOrNullAsync(
            input.InvoiceId
        );

        if (invoiceSummary is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        input.InvoiceSummary = invoiceSummary;

        if (invoiceSummary.Invoice.Status != InvoiceStatus.Issued)
        {
            ModelState.AddModelError(
                string.Empty,
                "Only issued invoices can have a payment attempt created."
            );
        }

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            // Render the MVC view with the prepared model and any validation messages.
            return View(input);
        }

        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentCustomerUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var result = await _customerInvoicePaymentService
            .CreatePaymentAttemptAsync(
                customerUserId,
                input.InvoiceId,
                input.IdempotencyKey,
                HttpContext.RequestAborted
            );

        if (!result.Succeeded)
        {
            AddPaymentAttemptFailureError(result.Failure);
            return View(input);
        }

        // Store a one-time confirmation message that will be displayed after the redirect.
        TempData["SuccessMessage"] = result.IsExistingAttempt
            ? "Your existing payment attempt was opened."
            : "Payment attempt created. It is pending administrator processing.";

        return RedirectToAction(
            nameof(PaymentDetails),
            new
            {
                paymentTransactionId =
                    result.Payment!.PaymentTransactionId
            }
        );
    }

    // Purpose:
    // Displays the authenticated customer's payment history with optional status filtering and pagination.
    //
    // Called by:
    // The GET MVC action for `/CustomerInvoices/PaymentHistory` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - status (PaymentTransactionStatus?): An optional filter or state value used to narrow or control the operation.
    // - pageNumber (int): The one-based page number requested for paginated results.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Delegates business rules and persistence to the appropriate application service.
    // 3. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Requests without a usable authenticated user identity are challenged.
    [HttpGet]
    public async Task<IActionResult> PaymentHistory(
        PaymentTransactionStatus? status,
        int pageNumber = 1
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentCustomerUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var page = await _customerInvoicePaymentService
            .GetMyPaymentsAsync(
                customerUserId,
                status,
                pageNumber,
                pageSize: 15,
                HttpContext.RequestAborted
            );

        // Render the MVC view with the prepared model and any validation messages.
        return View(new CustomerPaymentsListViewModel
        {
            Payments = page.Items,
            SelectedStatus = status,
            PageNumber = page.PageNumber,
            PageSize = page.PageSize,
            TotalCount = page.TotalCount
        });
    }

    // Purpose:
    // Displays the details of one payment transaction after applying the relevant access or ownership rules.
    //
    // Called by:
    // The GET MVC action for `/CustomerInvoices/PaymentDetails` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - paymentTransactionId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Delegates business rules and persistence to the appropriate application service.
    // 3. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    // - Requests without a usable authenticated user identity are challenged.
    [HttpGet]
    public async Task<IActionResult> PaymentDetails(
        Guid paymentTransactionId
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentCustomerUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var payment = await _customerInvoicePaymentService
            .GetPaymentAsync(
                customerUserId,
                paymentTransactionId,
                HttpContext.RequestAborted
            );

        if (payment is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(new CustomerPaymentDetailsViewModel
        {
            Payment = payment
        });
    }

    // Purpose:
    // Loads the invoice summary or null data needed by the surrounding invoice review, payment attempts, and payment history workflow.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - invoiceId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Delegates business rules and persistence to the appropriate application service.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private async Task<CustomerInvoiceSummary?> GetInvoiceSummaryOrNullAsync(
        Guid invoiceId
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentCustomerUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(customerUserId))
        {
            return null;
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        return await _customerInvoicePaymentService.GetInvoiceAsync(
            customerUserId,
            invoiceId,
            HttpContext.RequestAborted
        );
    }

    // Purpose:
    // Translates a service-layer failure into user-facing ModelState errors while keeping controller error handling consistent.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - failure (CustomerInvoicePaymentFailure): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    private void AddPaymentAttemptFailureError(
        CustomerInvoicePaymentFailure failure
    )
    {
        switch (failure)
        {
            case CustomerInvoicePaymentFailure.IdempotencyKeyRequired:
                ModelState.AddModelError(
                    nameof(
                        CreateCustomerPaymentAttemptViewModel
                            .IdempotencyKey
                    ),
                    "The payment request could not be identified safely. Return to the invoice and try again."
                );
                break;

            case CustomerInvoicePaymentFailure.InvoiceNotFound:
                ModelState.AddModelError(
                    string.Empty,
                    "Invoice not found."
                );
                break;

            case CustomerInvoicePaymentFailure.InvoiceNotPayable:
                ModelState.AddModelError(
                    string.Empty,
                    "This invoice is no longer payable."
                );
                break;

            case CustomerInvoicePaymentFailure.PendingPaymentAttemptExists:
                ModelState.AddModelError(
                    string.Empty,
                    "A payment attempt is already pending for this invoice. Check payment history."
                );
                break;

            case CustomerInvoicePaymentFailure.IdempotencyKeyAlreadyUsed:
                ModelState.AddModelError(
                    string.Empty,
                    "This payment request identifier was already used. Return to the invoice and start a new payment request."
                );
                break;

            case CustomerInvoicePaymentFailure.PaymentAttemptConflict:
                ModelState.AddModelError(
                    string.Empty,
                    "The payment attempt could not be created because the invoice changed. Refresh and try again."
                );
                break;

            default:
                ModelState.AddModelError(
                    string.Empty,
                    "The payment attempt could not be created."
                );
                break;
        }
    }

    // Purpose:
    // Reads the authenticated Identity user identifier from the current claims principal so subsequent operations can enforce authorization and ownership.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private string? GetCurrentCustomerUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    private static CreateCustomerPaymentAttemptViewModel
        BuildPaymentAttemptViewModel(
            CustomerInvoiceSummary invoiceSummary
        )
    {
        return new CreateCustomerPaymentAttemptViewModel
        {
            InvoiceId = invoiceSummary.Invoice.InvoiceId,
            IdempotencyKey = Guid.NewGuid().ToString("N"),
            InvoiceSummary = invoiceSummary
        };
    }
}
