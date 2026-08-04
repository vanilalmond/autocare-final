using AutoCare.Common.Constants;
using AutoCare.DTOs.RepairRecommendations;
using AutoCare.Models;
using AutoCare.Models.Enums;
using AutoCare.Services;
using AutoCare.ViewModels.RepairRecommendations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using System.Security.Claims;

namespace AutoCare.Controllers;

// This MVC controller provides customer repair-recommendation pages. It coordinates reviewing and accepting or rejecting mechanic recommendations.
// Access is intended for Customer users where authorization is declared. The controller keeps HTTP and view concerns here while delegating reusable business rules to services or carefully scoped Entity Framework queries.
// Actions return views, redirects, challenges, or not-found results without exposing internal database details.
[Authorize(Roles = AppRoles.Customer)]
public class CustomerRepairRecommendationsController : Controller
{
    private readonly IRepairRecommendationService _repairService;

    // Purpose:
    // Creates the controller and stores the dependencies required to serve its reviewing and accepting or rejecting mechanic recommendations actions.
    //
    // Used by:
    // ASP.NET Core dependency injection when the MVC controller is instantiated.
    //
    // Inputs:
    // - repairService (IRepairRecommendationService): The dependency supplied by ASP.NET Core dependency injection and retained for later controller actions.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    public CustomerRepairRecommendationsController(
        IRepairRecommendationService repairService
    )
    {
        _repairService = repairService;
    }

    // Purpose:
    // Displays the main reviewing and accepting or rejecting mechanic recommendations page, applying any available filters and pagination before rendering the view.
    //
    // Called by:
    // The GET MVC action for `/CustomerRepairRecommendations/Index` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - status (AdditionalRepairRecommendationStatus?): An optional filter or state value used to narrow or control the operation.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Delegates business rules and persistence to the appropriate application service.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Requests without a usable authenticated user identity are challenged.
    [HttpGet]
    public async Task<IActionResult> Index(
        AdditionalRepairRecommendationStatus? status
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (customerUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        // Delegate the business operation to the application service that owns its validation and persistence rules.
        var recommendations = await _repairService
            .GetCustomerRecommendationsAsync(
                customerUserId,
                status,
                HttpContext.RequestAborted
            );

        ViewBag.SelectedStatus = status;

        // Render the MVC view with the prepared model and any validation messages.
        return View(recommendations);
    }

    // Purpose:
    // Loads and displays the detailed record required by the reviewing and accepting or rejecting mechanic recommendations workflow.
    //
    // Called by:
    // The GET MVC action for `/CustomerRepairRecommendations/Details` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - recommendationId (Guid): The identifier used to locate and scope the relevant application record.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Maps domain records into view models or response structures intended for the user interface.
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
    public async Task<IActionResult> Details(Guid recommendationId)
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (customerUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        var recommendation = await GetOwnedRecommendationOrNullAsync(
            recommendationId,
            customerUserId
        );

        if (recommendation is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(new CustomerRepairRecommendationDetailsViewModel
        {
            Recommendation = recommendation
        });
    }

    // Purpose:
    // Displays the decide page after loading the existing record and any supporting options required by the form.
    //
    // Called by:
    // The GET MVC action for `/CustomerRepairRecommendations/Decide` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - recommendationId (Guid): The identifier used to locate and scope the relevant application record.
    // - decision (string): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Maps domain records into view models or response structures intended for the user interface.
    // 3. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    // - HTTP 404 when the requested record cannot be found within the permitted scope.
    // - An authentication challenge when a usable Identity user ID is unavailable.
    //
    // Failure handling:
    // - Missing or inaccessible records return HTTP 404 rather than exposing unrelated data.
    // - Requests without a usable authenticated user identity are challenged.
    [HttpGet]
    public async Task<IActionResult> Decide(
        Guid recommendationId,
        string decision
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (customerUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        var normalizedDecision = NormalizeDecision(decision);

        if (normalizedDecision is null)
        {
            return BadRequest();
        }

        var recommendation = await GetOwnedRecommendationOrNullAsync(
            recommendationId,
            customerUserId
        );

        if (recommendation is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        if (recommendation.Status !=
            AdditionalRepairRecommendationStatus.PendingCustomerApproval)
        {
            SetDecisionAlreadyRecordedMessage(
                recommendation,
                normalizedDecision
            );

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(Details),
                new { recommendationId }
            );
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View(
            CustomerRepairDecisionViewModel.FromRecommendation(
                recommendation,
                normalizedDecision
            )
        );
    }

    // Purpose:
    // Processes the submitted decide form, validates the request, delegates the business operation, and returns the appropriate view or redirect.
    //
    // Called by:
    // The POST MVC action for `/CustomerRepairRecommendations/Decide` under conventional controller routing.
    //
    // Authorization:
    // Intended for the Customer workflow. Controller-level authorization and any action-specific ownership checks apply before protected data is changed or displayed.
    //
    // Inputs:
    // - input (CustomerRepairDecisionViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Identifies the authenticated user so role and ownership boundaries can be enforced.
    // 2. Validates the submitted view model and redisplays the form when validation fails.
    // 3. Delegates business rules and persistence to the appropriate application service.
    // 4. Maps domain records into view models or response structures intended for the user interface.
    // 5. Stores a one-time success or error message for display after navigation.
    // 6. Redirects after success or a workflow-state change to prevent duplicate form submission.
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
    // - Database save or constraint failures are converted into safe messages without exposing persistence details.
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Decide(
        CustomerRepairDecisionViewModel input
    )
    {
        // Resolve the current Identity user before accessing account-scoped records or changing protected state.
        var customerUserId = GetCurrentUserId();

        // Stop the workflow when the authenticated user cannot be identified reliably.
        if (customerUserId is null)
        {
            // Request authentication again because the current principal does not contain a usable user identifier.
            return Challenge();
        }

        input.Decision = NormalizeDecision(input.Decision) ?? string.Empty;

        if (input.Decision is not "APPROVE" and not "REJECT")
        {
            ModelState.AddModelError(
                nameof(input.Decision),
                "Decision must be APPROVE or REJECT."
            );
        }

        if (input.Decision == "REJECT" &&
            string.IsNullOrWhiteSpace(input.Notes))
        {
            ModelState.AddModelError(
                nameof(input.Notes),
                "Provide a reason when rejecting a repair recommendation."
            );
        }

        var recommendation = await GetOwnedRecommendationOrNullAsync(
            input.RecommendationId,
            customerUserId
        );

        if (recommendation is null)
        {
            // Return HTTP 404 when the requested record is missing or outside the caller’s permitted scope.
            return NotFound();
        }

        if (recommendation.Status !=
            AdditionalRepairRecommendationStatus.PendingCustomerApproval)
        {
            SetDecisionAlreadyRecordedMessage(
                recommendation,
                input.Decision
            );

            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(
                nameof(Details),
                new { recommendationId = input.RecommendationId }
            );
        }

        // Redisplay the form when MVC validation has detected missing or invalid submitted values.
        if (!ModelState.IsValid)
        {
            // Render the MVC view with the prepared model and any validation messages.
            return View(
                RebuildDecisionViewModel(recommendation, input)
            );
        }

        // Execute the state-changing operation inside controlled exception handling so persistence failures produce safe user feedback.
        try
        {
            var result = await _repairService
                .SubmitCustomerDecisionAsync(
                    input.RecommendationId,
                    customerUserId,
                    new CustomerRepairDecisionRequest
                    {
                        Decision = input.Decision,
                        Notes = input.Notes
                    },
                    HttpContext.RequestAborted
                );

            if (!result.Succeeded)
            {
                if (result.Failure ==
                    RepairRecommendationFailure.RecommendationAlreadyDecided)
                {
                    var currentRecommendation =
                        await GetOwnedRecommendationOrNullAsync(
                            input.RecommendationId,
                            customerUserId
                        );

                    if (currentRecommendation is not null)
                    {
                        SetDecisionAlreadyRecordedMessage(
                            currentRecommendation,
                            input.Decision
                        );

                        return RedirectToAction(
                            nameof(Details),
                            new { recommendationId = input.RecommendationId }
                        );
                    }
                }

                AddDecisionFailureError(result.Failure);

                return View(
                    RebuildDecisionViewModel(recommendation, input)
                );
            }

            TempData["SuccessMessage"] =
                result.Recommendation!.Status ==
                AdditionalRepairRecommendationStatus.Approved
                    ? "Repair recommendation approved. Required parts have been reserved for your service."
                    : "Repair recommendation rejected.";

            return RedirectToAction(
                nameof(Details),
                new { recommendationId = input.RecommendationId }
            );
        }
        catch (PostgresException exception)
            when (exception.SqlState == "40001")
        {
            ModelState.AddModelError(
                string.Empty,
                "Inventory changed while your decision was being processed. Refresh and try again."
            );

            return View(RebuildDecisionViewModel(recommendation, input));
        }
        catch (DbUpdateException)
        {
            ModelState.AddModelError(
                string.Empty,
                "Your decision could not be saved. Refresh and try again."
            );

            return View(RebuildDecisionViewModel(recommendation, input));
        }
    }

    private async Task<AdditionalRepairRecommendation?>
        GetOwnedRecommendationOrNullAsync(
            Guid recommendationId,
            string customerUserId
        )
    {
        return await _repairService.GetCustomerRecommendationAsync(
            recommendationId,
            customerUserId,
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
    // - failure (RepairRecommendationFailure): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - Invalid input is returned to the same form with user-facing validation messages.
    private void AddDecisionFailureError(
        RepairRecommendationFailure failure
    )
    {
        switch (failure)
        {
            case RepairRecommendationFailure.InvalidCustomerDecision:
                ModelState.AddModelError(
                    nameof(CustomerRepairDecisionViewModel.Decision),
                    "Decision must be APPROVE or REJECT."
                );
                break;

            case RepairRecommendationFailure.RejectionReasonRequired:
                ModelState.AddModelError(
                    nameof(CustomerRepairDecisionViewModel.Notes),
                    "Provide a reason when rejecting a repair recommendation."
                );
                break;

            case RepairRecommendationFailure.RecommendationAlreadyDecided:
                ModelState.AddModelError(
                    string.Empty,
                    "This repair recommendation has already been decided."
                );
                break;

            case RepairRecommendationFailure.BookingServiceCentreRequired:
                ModelState.AddModelError(
                    string.Empty,
                    "This booking has no service centre available for part reservation."
                );
                break;

            case RepairRecommendationFailure.InvalidPartReservationData:
                ModelState.AddModelError(
                    string.Empty,
                    "One or more recommended parts have invalid reservation data."
                );
                break;

            case RepairRecommendationFailure.PartReservationAlreadyExists:
                ModelState.AddModelError(
                    string.Empty,
                    "Parts have already been reserved for this recommendation."
                );
                break;

            case RepairRecommendationFailure.PartNotInServiceCentreInventory:
            case RepairRecommendationFailure.PartInactive:
            case RepairRecommendationFailure.InsufficientPartStock:
            case RepairRecommendationFailure.InventoryReservationUnavailable:
                ModelState.AddModelError(
                    string.Empty,
                    "The recommended parts are no longer available at the selected service centre. You can reject this recommendation or contact the service centre."
                );
                break;

            default:
                ModelState.AddModelError(
                    string.Empty,
                    "The repair recommendation decision could not be completed."
                );
                break;
        }
    }


    // Purpose:
    // Supports the reviewing and accepting or rejecting mechanic recommendations workflow by performing the set decision already recorded message operation and returning a controller-appropriate result.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - recommendation (AdditionalRepairRecommendation): The value supplied by MVC model binding or by the calling helper.
    // - requestedDecision (string): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Stores a one-time success or error message for display after navigation.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private void SetDecisionAlreadyRecordedMessage(
        AdditionalRepairRecommendation recommendation,
        string requestedDecision
    )
    {
        var normalizedDecision = NormalizeDecision(requestedDecision);

        if (recommendation.Status ==
            AdditionalRepairRecommendationStatus.Approved)
        {
            // Store a one-time confirmation message that will be displayed after the redirect.
            TempData["SuccessMessage"] = normalizedDecision == "APPROVE"
                ? "This repair recommendation has already been approved. No further action is required."
                : "This repair recommendation has already been approved. Its recorded decision cannot be changed here.";

            return;
        }

        if (recommendation.Status ==
            AdditionalRepairRecommendationStatus.Rejected)
        {
            TempData["InfoMessage"] = normalizedDecision == "REJECT"
                ? "This repair recommendation has already been rejected. No further action is required."
                : "This repair recommendation has already been rejected. Its recorded decision cannot be changed here.";

            return;
        }

        if (recommendation.Status ==
            AdditionalRepairRecommendationStatus.Cancelled)
        {
            TempData["InfoMessage"] =
                "This repair recommendation was cancelled and no longer needs a customer decision.";

            return;
        }

        TempData["InfoMessage"] =
            "This repair recommendation is no longer awaiting a customer decision.";
    }

    // Purpose:
    // Supports the reviewing and accepting or rejecting mechanic recommendations workflow by performing the rebuild decision view model operation and returning a controller-appropriate result.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - recommendation (AdditionalRepairRecommendation): The value supplied by MVC model binding or by the calling helper.
    // - input (CustomerRepairDecisionViewModel): The submitted or prepared model containing the values required by the operation.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static CustomerRepairDecisionViewModel RebuildDecisionViewModel(
        AdditionalRepairRecommendation recommendation,
        CustomerRepairDecisionViewModel input
    )
    {
        var model = CustomerRepairDecisionViewModel.FromRecommendation(
            recommendation,
            input.Decision
        );

        model.Notes = input.Notes;

        return model;
    }

    // Purpose:
    // Normalizes optional user-entered text so blank values and surrounding whitespace are handled consistently before validation or persistence.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Inputs:
    // - decision (string?): The value supplied by MVC model binding or by the calling helper.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - The value or controller result required by the calling workflow.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    private static string? NormalizeDecision(string? decision)
    {
        var normalized = decision?.Trim().ToUpperInvariant();

        return normalized is "APPROVE" or "REJECT"
            ? normalized
            : null;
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
}
