using AutoCare.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.Areas.Identity.Pages.Account;

[AllowAnonymous]
// Type overview:
// Razor Page model that starts the email-based password-reset workflow for anonymous users without revealing whether an account exists.
public class ForgotPasswordModel : PageModel
{
    private readonly IEmailOtpAuthenticationService _otpAuthenticationService;

    // Purpose:
    // Initializes ForgotPasswordModel and stores the email OTP authentication service used to start reset challenges.
    //
    // Process:
    // The constructor performs dependency assignment only; operational work is deferred until a page handler, service method, interceptor callback, or worker operation is invoked.
    //
    // Returns:
    // Returns a ready ForgotPasswordModel instance created by dependency injection.
    public ForgotPasswordModel(
        IEmailOtpAuthenticationService otpAuthenticationService
    )
    {
        _otpAuthenticationService = otpAuthenticationService;
    }

    [BindProperty]
    public InputModel Input { get; set; } = new();

    // Type overview:
    // Page-specific input contract whose data-annotation attributes drive server-side and client-side form validation.
    public class InputModel
    {
        [Required(ErrorMessage = "Enter your email address.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [Display(Name = "Email Address")]
        // Email address entered by the user and normalized by the workflow before lookup or storage.
        public string Email { get; set; } = string.Empty;
    }

    // Purpose:
    // Displays the password-recovery form.
    //
    // Process:
    // The GET handler performs no data access because the page only needs an empty email field.
    //
    // Returns:
    // Returns the Razor Page for anonymous input.
    public void OnGet()
    {
    }

    // Purpose:
    // Starts a password-reset OTP challenge for the submitted email address.
    //
    // Process:
    // Validates the form, delegates account-safe challenge creation and email delivery to the OTP service, stores non-sensitive continuation data, and redirects to the reset page.
    //
    // Returns:
    // Returns the same page for validation/service failures or redirects with the challenge ID on success.
    public async Task<IActionResult> OnPostAsync()
    {
        // Step: Stop the workflow when data-annotation validation has rejected the submitted form values.
        if (!ModelState.IsValid)
        {
            return Page();
        }

        // Step: Delegate OTP creation, validation, expiry, and email handling to the authentication service.
        var result = await _otpAuthenticationService
            .StartPasswordResetAsync(
                Input.Email,
                HttpContext.RequestAborted
            );

        // Step: Handle the expected downstream failure before reading success-only data or changing application state.
        if (!result.Succeeded || result.ChallengeId is null)
        {
            ModelState.AddModelError(string.Empty, result.Message);
            // Step: Redisplay the Razor Page so validation messages and the submitted model remain available to the user.
            return Page();
        }

        TempData["InfoMessage"] =
            "If an active account exists for that email address, a verification code has been sent.";
        TempData["PasswordResetEmail"] =
            Input.Email.Trim().ToLowerInvariant();

        // Step: Redirect after success to avoid duplicate form submission and continue only to a trusted application destination.
        return RedirectToPage(
            "./ResetPassword",
            new { challengeId = result.ChallengeId }
        );
    }
}
