using AutoCare.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.Areas.Identity.Pages.Account;

[AllowAnonymous]
// Type overview:
// Razor Page model that verifies a password-reset OTP and replaces the account password after successful validation.
public class ResetPasswordModel : PageModel
{
    private readonly IEmailOtpAuthenticationService _otpAuthenticationService;

    // Purpose:
    // Initializes ResetPasswordModel and stores the email OTP authentication service used to validate reset challenges.
    //
    // Process:
    // The constructor performs dependency assignment only; operational work is deferred until a page handler, service method, interceptor callback, or worker operation is invoked.
    //
    // Returns:
    // Returns a ready ResetPasswordModel instance created by dependency injection.
    public ResetPasswordModel(
        IEmailOtpAuthenticationService otpAuthenticationService
    )
    {
        _otpAuthenticationService = otpAuthenticationService;
    }

    [BindProperty(SupportsGet = true)]
    // Unique identifier of the pending OTP challenge carried between requests.
    public Guid ChallengeId { get; set; }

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

        [Required(ErrorMessage = "Enter the verification code from your email.")]
        [RegularExpression(
            @"^\d{6}$",
            ErrorMessage = "Enter the 6-digit verification code."
        )]
        [Display(Name = "Verification Code")]
        // Six-digit email verification code submitted for the current OTP challenge.
        public string Code { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter a new password.")]
        [StringLength(
            100,
            MinimumLength = 8,
            ErrorMessage = "Password must be at least 8 characters."
        )]
        [DataType(DataType.Password)]
        [Display(Name = "New Password")]
        // Replacement password that will be applied after OTP verification.
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirm your new password.")]
        [DataType(DataType.Password)]
        [Compare(
            nameof(NewPassword),
            ErrorMessage = "Password confirmation does not match."
        )]
        [Display(Name = "Confirm New Password")]
        // Repeated new password used to validate the reset form.
        public string ConfirmNewPassword { get; set; } = string.Empty;
    }

    // Purpose:
    // Displays the OTP and new-password form for an existing reset challenge.
    //
    // Process:
    // Rejects an empty challenge ID, restores the normalized email from TempData when available, and keeps the challenge bound through the query string.
    //
    // Returns:
    // Returns the reset page or redirects to password recovery when the challenge is missing.
    public IActionResult OnGet()
    {
        // Step: Reject a missing challenge identifier because the OTP workflow cannot continue without its server-side state.
        if (ChallengeId == Guid.Empty)
        {
            return RedirectToPage("./ForgotPassword");
        }

        if (TempData["PasswordResetEmail"] is string email &&
            string.IsNullOrWhiteSpace(Input.Email))
        {
            Input.Email = email;
        }

        // Step: Redisplay the Razor Page so validation messages and the submitted model remain available to the user.
        return Page();
    }

    // Purpose:
    // Completes a password reset after validating the challenge, email, OTP code, and new password.
    //
    // Process:
    // Validates input, delegates challenge verification and Identity password replacement to the OTP service, displays distinct failures, and sets a success message.
    //
    // Returns:
    // Returns the page on failure or redirects to login after a successful reset.
    public async Task<IActionResult> OnPostAsync()
    {
        // Step: Reject a missing challenge identifier because the OTP workflow cannot continue without its server-side state.
        if (ChallengeId == Guid.Empty)
        {
            return RedirectToPage("./ForgotPassword");
        }

        // Step: Stop the workflow when data-annotation validation has rejected the submitted form values.
        if (!ModelState.IsValid)
        {
            return Page();
        }

        // Step: Delegate OTP creation, validation, expiry, and email handling to the authentication service.
        var result = await _otpAuthenticationService
            .ResetPasswordAsync(
                ChallengeId,
                Input.Email,
                Input.Code,
                Input.NewPassword,
                HttpContext.RequestAborted
            );

        // Step: Handle the expected downstream failure before reading success-only data or changing application state.
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors.Append(result.Message)
                         .Where(message => !string.IsNullOrWhiteSpace(message))
                         .Distinct(StringComparer.Ordinal))
            {
                ModelState.AddModelError(string.Empty, error);
            }

            // Step: Redisplay the Razor Page so validation messages and the submitted model remain available to the user.
            return Page();
        }

        TempData["SuccessMessage"] =
            "Your password has been reset. You can sign in with the new password.";

        // Step: Redirect after success to avoid duplicate form submission and continue only to a trusted application destination.
        return RedirectToPage("./Login");
    }

    // Purpose:
    // Requests a replacement OTP for an existing password-reset challenge.
    //
    // Process:
    // Validates that the challenge exists, calls the OTP service with the email, surfaces rate-limit or challenge errors, and redirects to prevent duplicate form submission.
    //
    // Returns:
    // Returns the page on failure or redirects back to the same challenge after success.
    public async Task<IActionResult> OnPostResendAsync()
    {
        // Step: Reject a missing challenge identifier because the OTP workflow cannot continue without its server-side state.
        if (ChallengeId == Guid.Empty)
        {
            return RedirectToPage("./ForgotPassword");
        }

        // Step: Delegate OTP creation, validation, expiry, and email handling to the authentication service.
        var result = await _otpAuthenticationService
            .ResendPasswordResetCodeAsync(
                ChallengeId,
                Input.Email,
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
            new { challengeId = ChallengeId }
        );
    }
}
