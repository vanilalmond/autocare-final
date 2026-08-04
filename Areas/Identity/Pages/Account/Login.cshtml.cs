using AutoCare.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.Areas.Identity.Pages.Account;

[AllowAnonymous]
// Type overview:
// Razor Page model that authenticates active AutoCare users and redirects them to a safe local destination after sign-in.
public class LoginModel : PageModel
{
    private readonly SignInManager<ApplicationUser> _signInManager;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ILogger<LoginModel> _logger;

    // Purpose:
    // Initializes LoginModel and stores ASP.NET Identity sign-in/user managers and the login logger.
    //
    // Process:
    // The constructor performs dependency assignment only; operational work is deferred until a page handler, service method, interceptor callback, or worker operation is invoked.
    //
    // Returns:
    // Returns a ready LoginModel instance created by dependency injection.
    public LoginModel(
        SignInManager<ApplicationUser> signInManager,
        UserManager<ApplicationUser> userManager,
        ILogger<LoginModel> logger
    )
    {
        _signInManager = signInManager;
        _userManager = userManager;
        _logger = logger;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    // Optional local destination to use after authentication or verification completes.
    public string? ReturnUrl { get; set; }

    // Type overview:
    // Page-specific input contract whose data-annotation attributes drive server-side and client-side form validation.
    public class InputModel
    {
        [Required(ErrorMessage = "Enter your email address.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [Display(Name = "Email Address")]
        // Email address entered by the user and normalized by the workflow before lookup or storage.
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your password.")]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        // Password entered for authentication; the value is handled only by ASP.NET Identity.
        public string Password { get; set; } = string.Empty;

        [Display(Name = "Keep me signed in")]
        // Whether the authentication cookie should persist across browser sessions.
        public bool RememberMe { get; set; }
    }

    // Purpose:
    // Displays the sign-in form and remembers the optional local destination requested before authentication.
    //
    // Process:
    // Stores the return URL for the form; no credential checks occur during GET.
    //
    // Returns:
    // Returns the login Razor Page.
    public void OnGet(string? returnUrl = null)
    {
        ReturnUrl = returnUrl;
    }

    // Purpose:
    // Authenticates an active user with the submitted email, password, and persistence preference.
    //
    // Process:
    // Normalizes the email, rejects missing/inactive accounts with a neutral message, asks Identity to verify the password, logs success, and redirects only to a local destination.
    //
    // Returns:
    // Returns the page with a generic error on failure or a local redirect on success.
    public async Task<IActionResult> OnPostAsync(
        string? returnUrl = null
    )
    {
        // A direct visit to the login page has no returnUrl.
        // Send authenticated users to the shared role-aware dashboard instead
        // of returning them to the anonymous public landing page.
        ReturnUrl = returnUrl ?? Url.Content("~/Home/Dashboard");

        // Step: Stop the workflow when data-annotation validation has rejected the submitted form values.
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var email = Input.Email.Trim().ToLowerInvariant();

        // Step: Delegate account or credential handling to ASP.NET Identity rather than implementing security logic in the page.
        var user = await _userManager.FindByEmailAsync(email);

        if (user is null || !user.IsActive)
        {
            ModelState.AddModelError(
                string.Empty,
                "Invalid email or password."
            );

            // Step: Redisplay the Razor Page so validation messages and the submitted model remain available to the user.
            return Page();
        }

        // Step: Delegate account or credential handling to ASP.NET Identity rather than implementing security logic in the page.
        var result = await _signInManager.PasswordSignInAsync(
            user,
            Input.Password,
            Input.RememberMe,
            lockoutOnFailure: false
        );

        if (result.Succeeded)
        {
            _logger.LogInformation(
                "User {Email} signed in.",
                email
            );

            // Step: Redirect after success to avoid duplicate form submission and continue only to a trusted application destination.
            return LocalRedirect(ReturnUrl);
        }

        ModelState.AddModelError(
            string.Empty,
            "Invalid email or password."
        );

        // Step: Redisplay the Razor Page so validation messages and the submitted model remain available to the user.
        return Page();
    }
}
