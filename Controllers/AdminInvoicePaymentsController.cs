using AutoCare.Common.Constants;
using AutoCare.Data;
using AutoCare.Models;
using AutoCare.Models.Enums;
using AutoCare.Services;
using AutoCare.ViewModels.AdminInvoicePayments;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Data;
using System.Security.Claims;

namespace AutoCare.Controllers;

// This MVC controller provides administrator invoice and payment pages. It coordinates invoice creation, payment review, and controlled test-payment processing.
// Access is intended for Admin users where authorization is declared. The controller keeps HTTP and view concerns here while delegating reusable business rules to services or carefully scoped Entity Framework queries.
// Actions return views, redirects, challenges, or not-found results without exposing internal database details.
[Authorize(Roles = AppRoles.Admin)]
public class AdminInvoicePaymentsController : Controller
{
    private const string TestManualProvider = "TEST_MANUAL";

    private readonly ApplicationDbContext _context;
    private readonly INotificationService _notificationService;

    // Purpose:
    // Creates the controller and stores the dependencies required to serve its invoice creation, payment review, and controlled test-payment processing actions.
    //
    // Used by:
    // ASP.NET Core dependency injection when the MVC controller is instantiated.
    //
    // Inputs:
    // - context (ApplicationDbContext): The dependency supplied by ASP.NET Core dependency injection and retained for later controller actions.
    // - notificationService (INotificationService): The dependency supplied by ASP.NET Core dependency injection and retained for later controller actions.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    public AdminInvoicePaymentsController(
        ApplicationDbContext context,
        INotificationService notificationService
    )
    {
        _context = context;
        _notificationService = notificationService;
    }

    // Purpose:
    // Displays the main invoice creation, payment review, and controlled test-payment processing page, applying any available filters and pagination before rendering the view.
    //
    // Called by:
    // The GET MVC action for `/AdminInvoicePayments/Index` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - status (InvoiceStatus?): An optional filter or state value used to narrow or control the operation.
    // - pageNumber (int): The one-based page number requested for paginated results.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    [HttpGet]
    public async Task<IActionResult> Index(
        InvoiceStatus? status,
        int pageNumber = 1
    )
    {
        pageNumber = Math.Max(pageNumber, 1);
        const int pageSize = 15;

        var query = InvoiceDetailsQuery();

        if (status.HasValue)
        {
            query = query.Where(invoice => invoice.Status == status.Value);
        }

        var totalCount = await query.CountAsync(HttpContext.RequestAborted);

        var invoices = await query
            .OrderByDescending(invoice => invoice.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(HttpContext.RequestAborted);

        // Render the MVC view with the prepared model and any validation messages.
        return View(new AdminInvoicesListViewModel
        {
            Invoices = invoices,
            SelectedStatus = status,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    // Purpose:
    // Loads and displays the detailed record required by the invoice creation, payment review, and controlled test-payment processing workflow.
    //
    // Called by:
    // The GET MVC action for `/AdminInvoicePayments/Details` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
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
        var invoice = await GetInvoiceDetailsAsync(invoiceId);

        if (invoice is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(new AdminInvoiceDetailsViewModel
        {
            Invoice = invoice
        });
    }

    // Purpose:
    // Displays the create invoice page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/AdminInvoicePayments/CreateInvoice` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Process:
    // 1. Builds or executes Entity Framework queries with the related data needed by the page.
    // 2. Delegates business rules and persistence to the appropriate application service.
    // 3. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    [HttpGet]
    public async Task<IActionResult> CreateInvoice()
    {
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var bookings = await _context.ServiceBookings
            .AsNoTracking()
            .Include(booking => booking.CustomerUser)
            .Include(booking => booking.Vehicle)
            .Include(booking => booking.BookingServiceItems)
            .Where(booking =>
                booking.Status == BookingStatus.Completed &&
                booking.Invoice == null
            )
            .OrderByDescending(booking => booking.UpdatedAt)
            .ToListAsync(HttpContext.RequestAborted);

        // Render the MVC view with the prepared model and any validation messages.
        return View(new CompletedBookingsForInvoiceViewModel
        {
            Bookings = bookings
        });
    }

    // Purpose:
    // Displays the create invoice for booking page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/AdminInvoicePayments/CreateInvoiceForBooking` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - bookingId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    // 2. Stores a one-time success or error message for display after navigation.
    // 3. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    [HttpGet]
    public async Task<IActionResult> CreateInvoiceForBooking(Guid bookingId)
    {
        var booking = await GetCompletedBookingWithoutInvoiceAsync(bookingId);

        if (booking is null)
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "A completed booking without an invoice was not found.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(nameof(CreateInvoice));
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(new AdminCreateInvoiceViewModel
        {
            BookingId = booking.BookingId,
            Booking = booking,
            CurrencyCode = "MYR"
        });
    }

    // Purpose:
    // Processes the submitted create invoice for booking form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminInvoicePayments/CreateInvoiceForBooking` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (AdminCreateInvoiceViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Validates the submitted view model and redisplays the form when validation fails.
    // 3. Builds or executes Entity Framework queries with the related data needed by the page.
    // 4. Delegates business rules and persistence to the appropriate application service.
    // 5. Persists the validated state changes to the database.
    // 6. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    // - Requests without a usable authenticated user identity are challenged.
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateInvoiceForBooking(
        AdminCreateInvoiceViewModel input
    )
    {
        var booking = await GetCompletedBookingWithoutInvoiceAsync(
            input.BookingId
        );

        if (booking is null)
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "This booking is no longer available for invoice creation.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(nameof(CreateInvoice));
        }

        input.Booking = booking;
        input.CurrencyCode = input.CurrencyCode?.Trim().ToUpperInvariant()
            ?? string.Empty;

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            // Render the MVC view with the prepared model and any validation messages.
            return View(input);
        }

        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var adminUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (string.IsNullOrWhiteSpace(adminUserId))
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            var subtotal = booking.BookingServiceItems.Sum(
                item => item.BasePriceAtBooking
            );
            var taxAmount = Math.Round(
                input.TaxAmount,
                2,
                MidpointRounding.AwayFromZero
            );

            var invoice = new Invoice
            {
                InvoiceNumber = await GenerateInvoiceNumberAsync(
                    HttpContext.RequestAborted
                ),
                BookingId = booking.BookingId,
                IssuedByUserId = adminUserId,
                Status = InvoiceStatus.Issued,
                CurrencyCode = input.CurrencyCode,
                Subtotal = subtotal,
                TaxAmount = taxAmount,
                TotalAmount = subtotal + taxAmount,
                Notes = NormalizeOptionalValue(input.Notes),
                IssuedAt = DateTimeOffset.UtcNow
            };

            foreach (var bookingItem in booking.BookingServiceItems)
            {
                invoice.InvoiceLineItems.Add(new InvoiceLineItem
                {
                    Description = bookingItem.ServiceNameSnapshot,
                    Quantity = 1,
                    UnitPrice = bookingItem.BasePriceAtBooking,
                    LineTotal = bookingItem.BasePriceAtBooking
                });
            }

            _context.Invoices.Add(invoice);

            _notificationService.Queue(
                booking.CustomerUserId,
                NotificationType.InvoiceIssued,
                "Invoice issued",
                $"Invoice {invoice.InvoiceNumber} is available for booking {booking.BookingReference}.",
                NotificationRelatedEntityType.Invoice,
                invoice.InvoiceId
            );

            await _context.SaveChangesAsync(HttpContext.RequestAborted);

            TempData["SuccessMessage"] =
                "Invoice created and issued to the customer.";

            return RedirectToAction(
                nameof(Details),
                new { invoiceId = invoice.InvoiceId }
            );
        }
        catch (PostgresException exception)
            when (exception.SqlState == "23505")
        {
            ModelState.AddModelError(
                string.Empty,
                "An invoice was created for this booking by another request. Refresh the page."
            );

            return View(input);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The invoice could not be saved. Refresh and try again."
            );

            return View(input);
        }
    }

    // Purpose:
    // Supports the invoice creation, payment review, and controlled test-payment processing workflow by performing the payment queue operation and returning a controller-appropriate result.
    //
    // Called by:
    // The GET MVC action for `/AdminInvoicePayments/PaymentQueue` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - status (PaymentTransactionStatus?): An optional filter or state value used to narrow or control the operation.
    // - pageNumber (int): The one-based page number requested for paginated results.
    //
    // Process:
    // 1. Maps domain records into view models or response structures intended for the user interface.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    [HttpGet]
    public async Task<IActionResult> PaymentQueue(
        PaymentTransactionStatus? status,
        int pageNumber = 1
    )
    {
        pageNumber = Math.Max(pageNumber, 1);
        const int pageSize = 20;

        var query = PaymentDetailsQuery();

        if (status.HasValue)
        {
            query = query.Where(payment => payment.Status == status.Value);
        }

        var totalCount = await query.CountAsync(HttpContext.RequestAborted);

        var payments = await query
            .OrderBy(payment =>
                payment.Status == PaymentTransactionStatus.Pending
                    ? 0
                    : 1
            )
            .ThenByDescending(payment => payment.CreatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(HttpContext.RequestAborted);

        // Render the MVC view with the prepared model and any validation messages.
        return View(new AdminPaymentQueueViewModel
        {
            Payments = payments,
            SelectedStatus = status,
            PageNumber = pageNumber,
            PageSize = pageSize,
            TotalCount = totalCount
        });
    }

    // Purpose:
    // Displays the details of one payment transaction after applying the relevant access or ownership rules.
    //
    // Called by:
    // The GET MVC action for `/AdminInvoicePayments/PaymentDetails` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - paymentTransactionId (Guid): The identifier used to locate and scope the relevant application record.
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
    public async Task<IActionResult> PaymentDetails(
        Guid paymentTransactionId
    )
    {
        var payment = await GetPaymentDetailsAsync(paymentTransactionId);

        if (payment is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(new AdminPaymentDetailsViewModel
        {
            Payment = payment
        });
    }

    // Purpose:
    // Displays the complete test payment page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/AdminInvoicePayments/CompleteTestPayment` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - paymentTransactionId (Guid): The identifier used to locate and scope the relevant application record.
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
    public async Task<IActionResult> CompleteTestPayment(
        Guid paymentTransactionId
    )
    {
        var payment = await GetPaymentDetailsAsync(paymentTransactionId);

        if (payment is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        if (!CanProcessTestPayment(payment))
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "Only pending TEST_MANUAL payment attempts for issued invoices can be completed.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(PaymentDetails),
                new { paymentTransactionId }
            );
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(new CompleteTestPaymentViewModel
        {
            PaymentTransactionId = payment.PaymentTransactionId,
            Payment = payment
        });
    }

    // Purpose:
    // Processes the submitted complete test payment form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminInvoicePayments/CompleteTestPayment` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (CompleteTestPaymentViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Validates the submitted view model and redisplays the form when validation fails.
    // 2. Builds or executes Entity Framework queries with the related data needed by the page.
    // 3. Delegates business rules and persistence to the appropriate application service.
    // 4. Uses a database transaction to keep related state changes atomic.
    // 5. Persists the validated state changes to the database.
    // 6. Stores a one-time success or error message for display after navigation.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CompleteTestPayment(
        CompleteTestPaymentViewModel input
    )
    {
        var displayPayment = await GetPaymentDetailsAsync(
            input.PaymentTransactionId
        );

        if (displayPayment is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        input.Payment = displayPayment;

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            // Render the MVC view with the prepared model and any validation messages.
            return View(input);
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        await using var transaction = await _context.Database
            // Start a database transaction so all related changes either succeed together or are rolled back together.
            .BeginTransactionAsync(
                IsolationLevel.Serializable,
                HttpContext.RequestAborted
            );

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            var payment = await GetTrackedPaymentWithDetailsAsync(
                input.PaymentTransactionId
            );

            if (payment is null)
            {
                await transaction.RollbackAsync(HttpContext.RequestAborted);
                return NotFound();
            }

            if (!CanProcessTestPayment(payment))
            {
                await transaction.RollbackAsync(HttpContext.RequestAborted);

                // Store a one-time user-facing message explaining why the requested workflow could not continue.
                TempData["ErrorMessage"] =
                    "This payment is no longer eligible for completion.";

                // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
                return RedirectToAction(
                    nameof(PaymentDetails),
                    new
                    {
                        paymentTransactionId =
                            input.PaymentTransactionId
                    }
                );
            }

            if (payment.Amount != payment.Invoice.TotalAmount ||
                payment.CurrencyCode != payment.Invoice.CurrencyCode)
            {
                await transaction.RollbackAsync(HttpContext.RequestAborted);

                ModelState.AddModelError(
                    string.Empty,
                    "The stored payment amount does not match the invoice total."
                );

                return View(input);
            }

            var providerReference = NormalizeOptionalValue(
                input.ProviderPaymentReference
            );

            if (providerReference is null)
            {
                providerReference =
                    $"TEST-{payment.PaymentTransactionId:N}"
                        .ToUpperInvariant();
            }

            var providerReferenceExists = await _context
                .PaymentTransactions
                .AsNoTracking()
                .AnyAsync(existingPayment =>
                    existingPayment.PaymentTransactionId !=
                        payment.PaymentTransactionId &&
                    existingPayment.PaymentProvider == TestManualProvider &&
                    existingPayment.ProviderPaymentReference ==
                        providerReference,
                    HttpContext.RequestAborted
                );

            if (providerReferenceExists)
            {
                await transaction.RollbackAsync(HttpContext.RequestAborted);

                ModelState.AddModelError(
                    nameof(input.ProviderPaymentReference),
                    "This provider payment reference is already used."
                );

                return View(input);
            }

            var now = DateTimeOffset.UtcNow;

            payment.Status = PaymentTransactionStatus.Succeeded;
            payment.ProviderPaymentReference = providerReference;
            payment.CompletedAt = now;
            payment.UpdatedAt = now;
            payment.FailureCode = null;
            payment.FailureMessage = null;

            payment.Invoice.Status = InvoiceStatus.Paid;
            payment.Invoice.PaymentReference = providerReference;
            payment.Invoice.PaidAt = now;
            payment.Invoice.UpdatedAt = now;

            var otherPendingPayments = await _context.PaymentTransactions
                .Where(existingPayment =>
                    existingPayment.InvoiceId == payment.InvoiceId &&
                    existingPayment.PaymentTransactionId !=
                        payment.PaymentTransactionId &&
                    existingPayment.Status == PaymentTransactionStatus.Pending
                )
                .ToListAsync(HttpContext.RequestAborted);

            foreach (var otherPayment in otherPendingPayments)
            {
                otherPayment.Status = PaymentTransactionStatus.Cancelled;
                otherPayment.FailureCode = "INVOICE_PAID_BY_OTHER_ATTEMPT";
                otherPayment.FailureMessage =
                    "Payment attempt was cancelled because the invoice was paid by another successful payment.";
                otherPayment.UpdatedAt = now;
            }

            _notificationService.Queue(
                payment.Invoice.Booking.CustomerUserId,
                NotificationType.InvoicePaid,
                "Invoice payment recorded",
                $"Payment for invoice {payment.Invoice.InvoiceNumber} has been recorded successfully.",
                NotificationRelatedEntityType.Invoice,
                payment.InvoiceId
            );

            await _context.SaveChangesAsync(HttpContext.RequestAborted);
            await transaction.CommitAsync(HttpContext.RequestAborted);

            TempData["SuccessMessage"] =
                "Payment completed and invoice marked as paid.";

            return RedirectToAction(
                nameof(PaymentDetails),
                new
                {
                    paymentTransactionId =
                        payment.PaymentTransactionId
                }
            );
        }
        catch (PostgresException exception)
            when (exception.SqlState == "40001")
        {
            await transaction.RollbackAsync(HttpContext.RequestAborted);

            ModelState.AddModelError(
                string.Empty,
                "The payment changed while this operation was being processed. Refresh and try again."
            );

            return View(input);
        }
        catch (DbUpdateException)
        {
            await transaction.RollbackAsync(HttpContext.RequestAborted);

            ModelState.AddModelError(
                string.Empty,
                "The payment could not be completed. Refresh and try again."
            );

            return View(input);
        }
    }

    // Purpose:
    // Displays the fail test payment page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/AdminInvoicePayments/FailTestPayment` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - paymentTransactionId (Guid): The identifier used to locate and scope the relevant application record.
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
    public async Task<IActionResult> FailTestPayment(
        Guid paymentTransactionId
    )
    {
        var payment = await GetPaymentDetailsAsync(paymentTransactionId);

        if (payment is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        if (!CanProcessTestPayment(payment))
        {
            // Store a one-time user-facing message explaining why the requested workflow could not continue.
            TempData["ErrorMessage"] =
                "Only pending TEST_MANUAL payment attempts for issued invoices can be marked as failed.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(PaymentDetails),
                new { paymentTransactionId }
            );
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(new FailTestPaymentViewModel
        {
            PaymentTransactionId = payment.PaymentTransactionId,
            Payment = payment,
            FailureCode = "TEST_PAYMENT_FAILED",
            FailureMessage = "Test payment was marked as failed."
        });
    }

    // Purpose:
    // Processes the submitted fail test payment form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/AdminInvoicePayments/FailTestPayment` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Admin workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (FailTestPaymentViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Validates the submitted view model and redisplays the form when validation fails.
    // 2. Builds or executes Entity Framework queries with the related data needed by the page.
    // 3. Delegates business rules and persistence to the appropriate application service.
    // 4. Persists the validated state changes to the database.
    // 5. Stores a one-time success or error message for display after navigation.
    // 6. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    // - Concurrent updates are reported so the user can refresh instead of overwriting newer data.
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> FailTestPayment(
        FailTestPaymentViewModel input
    )
    {
        var payment = await GetTrackedPaymentWithDetailsAsync(
            input.PaymentTransactionId
        );

        if (payment is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        input.Payment = payment;

        if (!CanProcessTestPayment(payment))
        {
            ModelState.AddModelError(
                string.Empty,
                "This payment is no longer eligible to be marked as failed."
            );
        }

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            // Render the MVC view with the prepared model and any validation messages.
            return View(input);
        }

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            var now = DateTimeOffset.UtcNow;

            payment.Status = PaymentTransactionStatus.Failed;
            payment.FailureCode = NormalizeOptionalValue(input.FailureCode)
                ?? "TEST_PAYMENT_FAILED";
            payment.FailureMessage = NormalizeOptionalValue(
                input.FailureMessage
            ) ?? "Test payment was marked as failed.";
            payment.FailedAt = now;
            payment.UpdatedAt = now;

            // Delegate the business operation to the application service that owns its validation and persistence rules.
            await _context.SaveChangesAsync(HttpContext.RequestAborted);

            // Store a one-time confirmation message that will be displayed after the redirect.
            TempData["SuccessMessage"] =
                "Payment attempt marked as failed.";

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(PaymentDetails),
                new
                {
                    paymentTransactionId =
                        payment.PaymentTransactionId
                }
            );
        }
        // Handle a stale write without overwriting changes saved by another request.
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The payment changed while this action was being processed. Refresh and try again."
            );

            return View(input);
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "The payment could not be updated. Refresh and try again."
            );

            return View(input);
        }
    }

    // Purpose:
    // Supports the invoice creation, payment review, and controlled test-payment processing workflow by performing the invoice details query operation and returning a controller-appropriate result.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Process:
    // 1. Builds or executes Entity Framework queries with the related data needed by the page.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private IQueryable<Invoice> InvoiceDetailsQuery()
    {
        // Build a scoped Entity Framework query and load only the related data required by this workflow.
        return _context.Invoices
            .AsNoTracking()
            .Include(invoice => invoice.Booking)
                .ThenInclude(booking => booking.CustomerUser)
            .Include(invoice => invoice.Booking)
                .ThenInclude(booking => booking.Vehicle)
            .Include(invoice => invoice.IssuedByUser)
            .Include(invoice => invoice.InvoiceLineItems)
            .Include(invoice => invoice.PaymentTransactions);
    }

    // Purpose:
    // Supports the invoice creation, payment review, and controlled test-payment processing workflow by performing the payment details query operation and returning a controller-appropriate result.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Process:
    // 1. Builds or executes Entity Framework queries with the related data needed by the page.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private IQueryable<PaymentTransaction> PaymentDetailsQuery()
    {
        // Build a scoped Entity Framework query and load only the related data required by this workflow.
        return _context.PaymentTransactions
            .AsNoTracking()
            .Include(payment => payment.Invoice)
                .ThenInclude(invoice => invoice.Booking)
                    .ThenInclude(booking => booking.CustomerUser)
            .Include(payment => payment.Invoice)
                .ThenInclude(invoice => invoice.Booking)
                    .ThenInclude(booking => booking.Vehicle);
    }

    // Purpose:
    // Loads the invoice details data needed by the surrounding invoice creation, payment review, and controlled test-payment processing workflow.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - invoiceId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private async Task<Invoice?> GetInvoiceDetailsAsync(Guid invoiceId)
    {
        return await InvoiceDetailsQuery()
            .FirstOrDefaultAsync(
                invoice => invoice.InvoiceId == invoiceId,
                HttpContext.RequestAborted
            );
    }

    private async Task<ServiceBooking?>
        GetCompletedBookingWithoutInvoiceAsync(Guid bookingId)
    {
        return await _context.ServiceBookings
            .Include(booking => booking.CustomerUser)
            .Include(booking => booking.Vehicle)
            .Include(booking => booking.BookingServiceItems)
            .Include(booking => booking.Invoice)
            .FirstOrDefaultAsync(booking =>
                booking.BookingId == bookingId &&
                booking.Status == BookingStatus.Completed &&
                booking.Invoice == null,
                HttpContext.RequestAborted
            );
    }

    // Purpose:
    // Loads the payment details data needed by the surrounding invoice creation, payment review, and controlled test-payment processing workflow.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - paymentTransactionId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private async Task<PaymentTransaction?> GetPaymentDetailsAsync(
        Guid paymentTransactionId
    )
    {
        return await PaymentDetailsQuery()
            .FirstOrDefaultAsync(
                payment =>
                    payment.PaymentTransactionId ==
                        paymentTransactionId,
                HttpContext.RequestAborted
            );
    }

    private async Task<PaymentTransaction?>
        GetTrackedPaymentWithDetailsAsync(
            Guid paymentTransactionId
        )
    {
        return await _context.PaymentTransactions
            .Include(payment => payment.Invoice)
                .ThenInclude(invoice => invoice.Booking)
                    .ThenInclude(booking => booking.CustomerUser)
            .FirstOrDefaultAsync(
                payment =>
                    payment.PaymentTransactionId ==
                        paymentTransactionId,
                HttpContext.RequestAborted
            );
    }

    // Purpose:
    // Generates the next invoice number  required by the current workflow while avoiding collisions with existing records.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - cancellationToken (CancellationToken): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Builds or executes Entity Framework queries with the related data needed by the page.
    // 2. Delegates business rules and persistence to the appropriate application service.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private async Task<string> GenerateInvoiceNumberAsync(
        CancellationToken cancellationToken
    )
    {
        string invoiceNumber;

        do
        {
            invoiceNumber = $"INV-{DateTime.UtcNow:yyyyMMdd}-" +
                            Guid.NewGuid()
                                .ToString("N")[..8]
                                .ToUpperInvariant();
        }
        // Delegate the business operation to the application service that owns its validation and persistence rules.
        while (await _context.Invoices.AnyAsync(
            invoice => invoice.InvoiceNumber == invoiceNumber,
            cancellationToken
        ));

        return invoiceNumber;
    }

    // Purpose:
    // Checks whether the current data satisfies the rules represented by can process test payment.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - payment (PaymentTransaction): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static bool CanProcessTestPayment(
        PaymentTransaction payment
    )
    {
        return payment.PaymentProvider == TestManualProvider &&
               payment.Status == PaymentTransactionStatus.Pending &&
               payment.Invoice.Status == InvoiceStatus.Issued;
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
    private string? GetCurrentUserId()
    {
        return User.FindFirstValue(ClaimTypes.NameIdentifier);
    }

    // Purpose:
    // Normalizes optional user-entered text so blank values and surrounding whitespace are handled consistently before validation or persistence.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - value (string?): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static string? NormalizeOptionalValue(string? value)
    {
        return string.IsNullOrWhiteSpace(value)
            ? null
            : value.Trim();
    }
}
