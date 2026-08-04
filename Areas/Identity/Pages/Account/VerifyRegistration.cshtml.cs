using AutoCare.Models;
using AutoCare.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.Areas.Identity.Pages.Account;

[AllowAnonymous]
// Type overview:
// Razor Page model that confirms a registration OTP, creates the customer account, signs the user in, and redirects safely.
public class VerifyRegistrationModel : PageModel
{
    private readonly IEmailOtpAuthenticationService _otpAuthenticationService;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly SignInManager<ApplicationUser> _signInManager;

    // Purpose:
    // Initializes VerifyRegistrationModel and stores the OTP service and Identity managers used to create and sign in the verified customer.
    //
    // Process:
    // The constructor performs dependency assignment only; operational work is deferred until a page handler, service method, interceptor callback, or worker operation is invoked.
    //
    // Returns:
    // Returns a ready VerifyRegistrationModel instance created by dependency injection.
    public VerifyRegistrationModel(
        IEmailOtpAuthenticationService otpAuthenticationService,
        UserManager<ApplicationUser> userManager,
        SignInManager<ApplicationUser> signInManager
    )
    {
        _otpAuthenticationService = otpAuthenticationService;
        _userManager = userManager;
        _signInManager = signInManager;
    }

    [BindProperty(SupportsGet = true)]
    // Unique identifier of the pending OTP challenge carried between requests.
    public Guid ChallengeId { get; set; }

    [BindProperty(SupportsGet = true)]
    // Optional local destination to use after authentication or verification completes.
    public string? ReturnUrl { get; set; }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    // Type overview:
    // Page-specific input contract whose data-annotation attributes drive server-side and client-side form validation.
    public class InputModel
    {
        [Required(ErrorMessage = "Enter the verification code from your email.")]
        [RegularExpression(
            @"^\d{6}$",
            ErrorMessage = "Enter the 6-digit verification code."
        )]
        [Display(Name = "Verification Code")]
        // Six-digit email verification code submitted for the current OTP challenge.
        public string Code { get; set; } = string.Empty;
    }

    // Purpose:
    // Displays the registration-verification page for a valid pending challenge.
    //
    // Process:
    // Rejects missing challenge IDs and normalizes the return URL before rendering.
    //
    // Returns:
    // Returns the verification page or redirects to registration when the challenge is missing.
    public IActionResult OnGet()
    {
        // Step: Reject a missing challenge identifier because the OTP workflow cannot continue without its server-side state.
        if (ChallengeId == Guid.Empty)
        {
            return RedirectToPage("./Register");
        }

        ReturnUrl = GetSafeReturnUrl(ReturnUrl);

        // Step: Redisplay the Razor Page so validation messages and the submitted model remain available to the user.
        return Page();
    }

    // Purpose:
    // Confirms the registration OTP, resolves the newly created user, signs the customer in, and redirects safely.
    //
    // Process:
    // Validates the challenge and code, delegates account creation to the OTP service, loads the resulting Identity user, signs in without persistence, and stores a confirmation message.
    //
    // Returns:
    // Returns the page for invalid/failed verification or redirects to the safe destination on success.
    public async Task<IActionResult> OnPostAsync()
    {
        ReturnUrl = GetSafeReturnUrl(ReturnUrl);

        // Step: Reject a missing challenge identifier because the OTP workflow cannot continue without its server-side state.
        if (ChallengeId == Guid.Empty)
        {
            return RedirectToPage("./Register");
        }

        // Step: Stop the workflow when data-annotation validation has rejected the submitted form values.
        if (!ModelState.IsValid)
        {
            return Page();
        }

        // Step: Delegate OTP creation, validation, expiry, and email handling to the authentication service.
        var result = await _otpAuthenticationService
            .ConfirmCustomerRegistrationAsync(
                ChallengeId,
                Input.Code,
                HttpContext.RequestAborted
            );

        // Step: Handle the expected downstream failure before reading success-only data or changing application state.
        if (!result.Succeeded || string.IsNullOrWhiteSpace(result.UserId))
        {
            ModelState.AddModelError(string.Empty, result.Message);
            // Step: Redisplay the Razor Page so validation messages and the submitted model remain available to the user.
            return Page();
        }

        // Step: Delegate account or credential handling to ASP.NET Identity rather than implementing security logic in the page.
        var user = await _userManager.FindByIdAsync(result.UserId);

        if (user is null)
        {
            ModelState.AddModelError(
                string.Empty,
                "The account was created but could not be signed in. Please sign in normally."
            );

            // Step: Redisplay the Razor Page so validation messages and the submitted model remain available to the user.
            return Page();
        }

        await _signInManager.SignInAsync(user, isPersistent: false);

        TempData["SuccessMessage"] =
            "Your email has been verified and your customer account is ready.";

        // Step: Redirect after success to avoid duplicate form submission and continue only to a trusted application destination.
        return LocalRedirect(ReturnUrl!);
    }

    // Purpose:
    // Requests another registration OTP for the current challenge.
    //
    // Process:
    // Normalizes the return URL, validates the challenge ID, calls the OTP service, surfaces failure messages, and redirects using the same continuation data.
    //
    // Returns:
    // Returns the page on failure or redirects back to verification on success.
    public async Task<IActionResult> OnPostResendAsync()
    {
        ReturnUrl = GetSafeReturnUrl(ReturnUrl);

        // Step: Reject a missing challenge identifier because the OTP workflow cannot continue without its server-side state.
        if (ChallengeId == Guid.Empty)
        {
            return RedirectToPage("./Register");
        }

        // Step: Delegate OTP creation, validation, expiry, and email handling to the authentication service.
        var result = await _otpAuthenticationService
            .ResendRegistrationCodeAsync(
                ChallengeId,
                HttpContext.RequestAborted
            );

        // Step: Handle the expected downstream failure before reading success-only data or changing application state.
        if (!result.Succeeded)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            // Step: Redisplay the Razor Page so validation messages and the submitted model remain available to the user.
            return Page();
        }

        TempData["InfoMessage"] = result.Message;

        // Step: Redirect after success to avoid duplicate form submission and continue only to a trusted application destination.
        return RedirectToPage(
            new
            {
                challengeId = ChallengeId,
                returnUrl = ReturnUrl
            }
        );
    }

    // Purpose:
    // Constrains post-verification navigation to local application URLs.
    //
    // Process:
    // Uses URL validation to reject external destinations and substitutes the role-aware dashboard.
    //
    // Returns:
    // Returns a safe local redirect target.
    private string GetSafeReturnUrl(string? returnUrl)
    {
        return Url.IsLocalUrl(returnUrl)
            ? returnUrl!
            : Url.Content("~/Home/Dashboard");
    }
}
