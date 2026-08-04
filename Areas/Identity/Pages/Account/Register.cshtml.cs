using AutoCare.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using System.ComponentModel.DataAnnotations;

namespace AutoCare.Areas.Identity.Pages.Account;

[AllowAnonymous]
// Type overview:
// Razor Page model that collects customer registration details and starts email OTP verification before an account is created.
public class RegisterModel : PageModel
{
    private readonly IEmailOtpAuthenticationService _otpAuthenticationService;
    private readonly ILogger<RegisterModel> _logger;

    // Purpose:
    // Initializes RegisterModel and stores the email OTP registration service and audit logger.
    //
    // Process:
    // The constructor performs dependency assignment only; operational work is deferred until a page handler, service method, interceptor callback, or worker operation is invoked.
    //
    // Returns:
    // Returns a ready RegisterModel instance created by dependency injection.
    public RegisterModel(
        IEmailOtpAuthenticationService otpAuthenticationService,
        ILogger<RegisterModel> logger
    )
    {
        _otpAuthenticationService = otpAuthenticationService;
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
        [Required(ErrorMessage = "Enter your full name.")]
        [StringLength(
            120,
            MinimumLength = 2,
            ErrorMessage = "Full name must be between 2 and 120 characters."
        )]
        [Display(Name = "Full Name")]
        // Customer display name stored on the Identity account after registration succeeds.
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your email address.")]
        [EmailAddress(ErrorMessage = "Enter a valid email address.")]
        [Display(Name = "Email Address")]
        // Email address entered by the user and normalized by the workflow before lookup or storage.
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Enter your mobile number.")]
        [Phone(ErrorMessage = "Enter a valid mobile number.")]
        [StringLength(
            30,
            ErrorMessage = "Mobile number cannot exceed 30 characters."
        )]
        [Display(Name = "Mobile Number")]
        // Customer contact number collected during registration.
        public string PhoneNumber { get; set; } = string.Empty;

        [Required(ErrorMessage = "Create a password.")]
        [StringLength(
            100,
            MinimumLength = 8,
            ErrorMessage = "Password must be at least 8 characters."
        )]
        [DataType(DataType.Password)]
        [Display(Name = "Password")]
        // Password entered for authentication; the value is handled only by ASP.NET Identity.
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Confirm your password.")]
        [DataType(DataType.Password)]
        [Compare(
            nameof(Password),
            ErrorMessage = "Password confirmation does not match."
        )]
        [Display(Name = "Confirm Password")]
        // Repeated password used by validation to detect typing mistakes.
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    // Purpose:
    // Displays the customer-registration form with a validated local return destination.
    //
    // Process:
    // Normalizes the requested destination through GetSafeReturnUrl to prevent open redirects.
    //
    // Returns:
    // Returns the registration Razor Page.
    public void OnGet(string? returnUrl = null)
    {
        ReturnUrl = GetSafeReturnUrl(returnUrl);
    }

    // Purpose:
    // Begins customer registration by creating and emailing an OTP challenge rather than immediately creating an account.
    //
    // Process:
    // Validates form input, passes pending customer details to the OTP service, surfaces distinct service errors, logs the request, and redirects to verification.
    //
    // Returns:
    // Returns the page for invalid input/failure or redirects with the challenge ID on success.
    public async Task<IActionResult> OnPostAsync(
        string? returnUrl = null
    )
    {
        ReturnUrl = GetSafeReturnUrl(returnUrl);

        // Step: Stop the workflow when data-annotation validation has rejected the submitted form values.
        if (!ModelState.IsValid)
        {
            return Page();
        }

        // Step: Delegate OTP creation, validation, expiry, and email handling to the authentication service.
        var result = await _otpAuthenticationService
            .StartCustomerRegistrationAsync(
                new PendingCustomerRegistration
                {
                    FullName = Input.FullName,
                    Email = Input.Email,
                    PhoneNumber = Input.PhoneNumber,
                    Password = Input.Password
                },
                HttpContext.RequestAborted
            );

        // Step: Handle the expected downstream failure before reading success-only data or changing application state.
        if (!result.Succeeded || result.ChallengeId is null)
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

        _logger.LogInformation(
            "Customer registration email OTP requested for {Email}.",
            Input.Email.Trim().ToLowerInvariant()
        );

        // Step: Redirect after success to avoid duplicate form submission and continue only to a trusted application destination.
        return RedirectToPage(
            "./VerifyRegistration",
            new
            {
                challengeId = result.ChallengeId,
                returnUrl = ReturnUrl
            }
        );
    }

    // Purpose:
    // Prevents open-redirect vulnerabilities by accepting only application-local return URLs.
    //
    // Process:
    // Checks the candidate with Razor Pages URL validation and falls back to the shared dashboard.
    //
    // Returns:
    // Returns a safe local URL that can be used by LocalRedirect.
    private string GetSafeReturnUrl(string? returnUrl)
    {
        return Url.IsLocalUrl(returnUrl)
            ? returnUrl!
            : Url.Content("~/Home/Dashboard");
    }
}
