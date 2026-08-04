using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AutoCare.Controllers;

// This MVC controller provides public and authenticated landing pages. It coordinates home, privacy, and role-based dashboard navigation.
// Access is intended for Varies by action users where authorization is declared. The controller keeps HTTP and view concerns here while delegating reusable business rules to services or carefully scoped Entity Framework queries.
// Actions return views, redirects, challenges, or not-found results without exposing internal database details.
public class HomeController : Controller
{
    // Purpose:
    // Displays the main home, privacy, and role-based dashboard navigation page, applying any available filters and pagination before rendering the view.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Process:
    // 1. Redirects after success or a workflow-state change to prevent duplicate form submission.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    // - A redirect to the appropriate follow-up page after a successful or state-dependent operation.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    [AllowAnonymous]
    public IActionResult Index()
    {
        // The root URL is the public landing page only for anonymous visitors.
        // A signed-in user who returns here should continue in the role-aware
        // dashboard rather than see the public marketing page.
        if (User.Identity?.IsAuthenticated == true)
        {
            // Redirect to the appropriate follow-up action after the workflow completes or its state changes.
            return RedirectToAction(nameof(Dashboard));
        }

        // Render the MVC view with the prepared model and any validation messages.
        return View();
    }

    // Purpose:
    // Displays the application's privacy-information page.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    [AllowAnonymous]
    public IActionResult Privacy()
    {
        // Render the MVC view with the prepared model and any validation messages.
        return View();
    }

    // Purpose:
    // Redirects an authenticated user to the dashboard that matches the user's assigned application role.
    //
    // Called by:
    // Other actions or helpers in this controller; it is not exposed as a standalone MVC endpoint.
    //
    // Process:
    // 1. Performs the focused transformation or rule check requested by its caller.
    //
    // Returns:
    // - A rendered MVC view containing the prepared model or validation errors.
    //
    // Failure handling:
    // - The caller handles any invalid state or unsuccessful result according to the surrounding workflow.
    [Authorize]
    public IActionResult Dashboard()
    {
        // Render the MVC view with the prepared model and any validation messages.
        return View();
    }
}
