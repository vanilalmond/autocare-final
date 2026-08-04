using AutoCare.Common.Responses;
using AutoCare.DTOs.Auth;
using AutoCare.Models;
using AutoCare.Services;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;

namespace AutoCare.Controllers.Api;

// Controller responsibility:
// Provides public authentication endpoints for registration, email OTP
// confirmation, password recovery, login, and retrieval of the current
// authenticated user's profile. Sensitive authentication rules are delegated to
// ASP.NET Core Identity, JwtTokenService, and IEmailOtpAuthenticationService.
//
// Security and design notes:
// - Registration, OTP, password-reset, and login actions are intentionally
//   anonymous; the current-user endpoint requires JWT authentication.
// - The controller returns DTOs and stable error codes instead of exposing
//   Identity entities or raw authentication exceptions.
[ApiController]
[Route("api/auth")]
public class AuthApiController : ControllerBase
{
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly JwtTokenService _jwtTokenService;
    private readonly IEmailOtpAuthenticationService _otpAuthenticationService;

    // Purpose:
    // Initializes AuthApiController and stores the dependencies required by its
    // API request handlers.
    //
    // Called by:
    // ASP.NET Core dependency injection when the controller is instantiated for an
    // incoming request.
    //
    // Inputs:
    // - userManager (UserManager<ApplicationUser>): ASP.NET Core Identity manager
    // used to find users, validate passwords, and read roles.
    // - jwtTokenService (JwtTokenService): Injected application service that owns
    // the related business workflow and data access.
    // - otpAuthenticationService (IEmailOtpAuthenticationService): Injected
    // application service that owns the related business workflow and data access.
    //
    // Process:
    // 1. Stores each injected dependency in a private read-only field so all
    // request handlers use the configured application services or database
    // context.
    // 2. Performs no business operation or database query during construction.
    //
    // Returns:
    // - No return value; ASP.NET Core receives the initialized controller
    // instance.
    public AuthApiController(
        UserManager<ApplicationUser> userManager,
        JwtTokenService jwtTokenService,
        IEmailOtpAuthenticationService otpAuthenticationService
    )
    {
        // Store `userManager` in `_userManager` so later request handlers can reuse the injected dependency.
        _userManager = userManager;
        // Store `jwtTokenService` in `_jwtTokenService` so later request handlers can reuse the injected dependency.
        _jwtTokenService = jwtTokenService;
        // Store `otpAuthenticationService` in `_otpAuthenticationService` so later request handlers can reuse the injected dependency.
        _otpAuthenticationService = otpAuthenticationService;
    }

    // Registration deliberately creates no account yet. A valid emailed OTP
    // must be confirmed through register/confirm before an account exists.
    // Purpose:
    // Starts customer registration by validating the submitted account details and
    // sending an email OTP challenge instead of creating an immediately active
    // account.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - POST /api/auth/register
    // - Anonymous endpoint; no JWT is required for this authentication step.
    //
    // Inputs:
    // - request (RegisterRequest): Validated request DTO populated from the
    // submitted JSON request body.
    //
    // Process:
    // 1. Delegates the start customer registration business operation to
    // `_otpAuthenticationService.StartCustomerRegistrationAsync`, which owns the
    // related domain validation and persistence rules.
    //
    // Returns:
    // - HTTP 400 when submitted data or the current workflow state is invalid.
    // - HTTP 202 confirming that the request was accepted and the OTP or
    // background-style operation was initiated.
    [AllowAnonymous]
    [HttpPost("register")]
    public async Task<ActionResult<ApiResponse<EmailOtpChallengeResponse>>>
        Register(
            [FromBody] RegisterRequest request
        )
    {
        // Delegate the start customer registration workflow to `_otpAuthenticationService.StartCustomerRegistrationAsync`, where the related business rules are enforced.
        var result = await _otpAuthenticationService
            .StartCustomerRegistrationAsync(
                new PendingCustomerRegistration
                {
                    FullName = request.FullName,
                    Email = request.Email,
                    PhoneNumber = request.PhoneNumber,
                    Password = request.Password
                },
                HttpContext.RequestAborted
            );

        // Stop when the service reports failure and translate its validation details into the appropriate API error response.
        if (!result.Succeeded || result.ChallengeId is null ||
            result.ExpiresAt is null)
        {
            // Return HTTP 400 with a safe explanation of the invalid request or workflow state.
            return BadRequest(new ApiErrorResponse
            {
                Code = "REGISTRATION_OTP_NOT_SENT",
                Message = result.Message,
                TraceId = HttpContext.TraceIdentifier,
                Errors = ToErrors(result)
            });
        }

        // Return HTTP 202 with the OTP challenge identifier and expiry time.
        return Accepted(
            ApiResponse<EmailOtpChallengeResponse>.SuccessResponse(
                new EmailOtpChallengeResponse
                {
                    ChallengeId = result.ChallengeId.Value,
                    ExpiresAt = result.ExpiresAt.Value
                },
                "Verification code sent. Confirm it before signing in.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Validates the registration OTP, creates the customer Identity account,
    // assigns the customer role, and returns a JWT authentication response.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - POST /api/auth/register/confirm
    // - Anonymous endpoint; no JWT is required for this authentication step.
    //
    // Inputs:
    // - request (ConfirmRegistrationOtpRequest): Validated request DTO populated
    // from the submitted JSON request body.
    //
    // Process:
    // 1. Delegates the confirm customer registration business operation to
    // `_otpAuthenticationService.ConfirmCustomerRegistrationAsync`, which owns the
    // related domain validation and persistence rules.
    // 2. Delegates the find by id business operation to
    // `_userManager.FindByIdAsync`, which owns the related domain validation and
    // persistence rules.
    // 3. Delegates the create token business operation to
    // `_jwtTokenService.CreateTokenAsync`, which owns the related domain
    // validation and persistence rules.
    //
    // Returns:
    // - HTTP 201 when the requested resource or account is created successfully.
    // - HTTP 500 when an unexpected internal state prevents the workflow from
    // completing safely.
    // - HTTP 400 when submitted data or the current workflow state is invalid.
    [AllowAnonymous]
    [HttpPost("register/confirm")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>>
        ConfirmRegistration(
            [FromBody] ConfirmRegistrationOtpRequest request
        )
    {
        // Delegate the confirm customer registration workflow to `_otpAuthenticationService.ConfirmCustomerRegistrationAsync`, where the related business rules are enforced.
        var result = await _otpAuthenticationService
            .ConfirmCustomerRegistrationAsync(
                request.ChallengeId,
                request.Code,
                HttpContext.RequestAborted
            );

        // Stop when the service reports failure and translate its validation details into the appropriate API error response.
        if (!result.Succeeded || string.IsNullOrWhiteSpace(result.UserId))
        {
            // Return HTTP 400 with a safe explanation of the invalid request or workflow state.
            return BadRequest(new ApiErrorResponse
            {
                Code = "REGISTRATION_OTP_INVALID",
                Message = result.Message,
                TraceId = HttpContext.TraceIdentifier,
                Errors = ToErrors(result)
            });
        }

        // Delegate the find by id workflow to `_userManager.FindByIdAsync`, where the related business rules are enforced.
        var user = await _userManager.FindByIdAsync(result.UserId);

        // Stop the workflow when the required record or value could not be found.
        if (user is null)
        {
            // Return a generic server error for an unexpected failure that has no more specific mapping.
            return StatusCode(
                StatusCodes.Status500InternalServerError,
                new ApiErrorResponse
                {
                    Code = "REGISTRATION_COMPLETION_FAILED",
                    Message = "The account could not be completed.",
                    TraceId = HttpContext.TraceIdentifier
                }
            );
        }

        // Delegate the create token workflow to `_jwtTokenService.CreateTokenAsync`, where the related business rules are enforced.
        var authResponse = await _jwtTokenService.CreateTokenAsync(user);

        // Return HTTP 201 with the newly created account and JWT authentication response.
        return StatusCode(
            StatusCodes.Status201Created,
            ApiResponse<AuthResponse>.SuccessResponse(
                authResponse,
                "Email verified and customer account created successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Starts password recovery by validating the email address and sending a
    // password-reset OTP without revealing whether an account exists.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - POST /api/auth/forgot-password
    // - Anonymous endpoint; no JWT is required for this authentication step.
    //
    // Inputs:
    // - request (ForgotPasswordRequest): Validated request DTO populated from the
    // submitted JSON request body.
    //
    // Process:
    // 1. Delegates the start password reset business operation to
    // `_otpAuthenticationService.StartPasswordResetAsync`, which owns the related
    // domain validation and persistence rules.
    //
    // Returns:
    // - HTTP 503 when the required external delivery or support service is
    // temporarily unavailable.
    // - HTTP 202 confirming that the request was accepted and the OTP or
    // background-style operation was initiated.
    [AllowAnonymous]
    [HttpPost("forgot-password")]
    public async Task<ActionResult<ApiResponse<EmailOtpChallengeResponse>>>
        ForgotPassword(
            [FromBody] ForgotPasswordRequest request
        )
    {
        // Delegate the start password reset workflow to `_otpAuthenticationService.StartPasswordResetAsync`, where the related business rules are enforced.
        var result = await _otpAuthenticationService
            .StartPasswordResetAsync(
                request.Email,
                HttpContext.RequestAborted
            );

        // Stop when the service reports failure and translate its validation details into the appropriate API error response.
        if (!result.Succeeded || result.ChallengeId is null ||
            result.ExpiresAt is null)
        {
            // Return a generic server error for an unexpected failure that has no more specific mapping.
            return StatusCode(
                StatusCodes.Status503ServiceUnavailable,
                new ApiErrorResponse
                {
                    Code = "PASSWORD_RESET_OTP_NOT_SENT",
                    Message = result.Message,
                    TraceId = HttpContext.TraceIdentifier
                }
            );
        }

        // Return HTTP 202 with the OTP challenge identifier and expiry time.
        return Accepted(
            ApiResponse<EmailOtpChallengeResponse>.SuccessResponse(
                new EmailOtpChallengeResponse
                {
                    ChallengeId = result.ChallengeId.Value,
                    ExpiresAt = result.ExpiresAt.Value
                },
                "If an active account exists for that email address, a verification code has been sent.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Validates the password-reset OTP and replaces the account password through
    // ASP.NET Core Identity.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - POST /api/auth/reset-password
    // - Anonymous endpoint; no JWT is required for this authentication step.
    //
    // Inputs:
    // - request (ResetPasswordWithOtpRequest): Validated request DTO populated
    // from the submitted JSON request body.
    //
    // Process:
    // 1. Delegates the reset password business operation to
    // `_otpAuthenticationService.ResetPasswordAsync`, which owns the related
    // domain validation and persistence rules.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    // - HTTP 400 when submitted data or the current workflow state is invalid.
    [AllowAnonymous]
    [HttpPost("reset-password")]
    public async Task<ActionResult<ApiResponse<object>>>
        ResetPassword(
            [FromBody] ResetPasswordWithOtpRequest request
        )
    {
        // Delegate the reset password workflow to `_otpAuthenticationService.ResetPasswordAsync`, where the related business rules are enforced.
        var result = await _otpAuthenticationService
            .ResetPasswordAsync(
                request.ChallengeId,
                request.Email,
                request.Code,
                request.NewPassword,
                HttpContext.RequestAborted
            );

        // Stop when the service reports failure and translate its validation details into the appropriate API error response.
        if (!result.Succeeded)
        {
            // Return HTTP 400 with a safe explanation of the invalid request or workflow state.
            return BadRequest(new ApiErrorResponse
            {
                Code = "PASSWORD_RESET_OTP_INVALID",
                Message = result.Message,
                TraceId = HttpContext.TraceIdentifier,
                Errors = ToErrors(result)
            });
        }

        // Return HTTP 200 with the requested or updated data and the current trace identifier.
        return Ok(
            ApiResponse<object>.SuccessResponse(
                new { },
                "Password reset completed.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Authenticates an active user with email and password, loads the assigned
    // role, and issues a JWT access token for subsequent API requests.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - POST /api/auth/login
    // - Anonymous endpoint; no JWT is required for this authentication step.
    //
    // Inputs:
    // - request (LoginRequest): Validated request DTO populated from the submitted
    // JSON request body.
    //
    // Process:
    // 1. Delegates the find by email business operation to
    // `_userManager.FindByEmailAsync`, which owns the related domain validation
    // and persistence rules.
    // 2. Delegates the check password business operation to
    // `_userManager.CheckPasswordAsync`, which owns the related domain validation
    // and persistence rules.
    // 3. Delegates the create token business operation to
    // `_jwtTokenService.CreateTokenAsync`, which owns the related domain
    // validation and persistence rules.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    // - HTTP 401 when the authenticated user cannot be resolved from the JWT
    // claims.
    [AllowAnonymous]
    [HttpPost("login")]
    public async Task<ActionResult<ApiResponse<AuthResponse>>> Login(
        [FromBody] LoginRequest request
    )
    {
        // Normalize the email address before Identity performs account lookup.
        var email = request.Email.Trim().ToLowerInvariant();

        // Delegate the find by email workflow to `_userManager.FindByEmailAsync`, where the related business rules are enforced.
        var user = await _userManager.FindByEmailAsync(email);

        // Delegate the check password workflow to `_userManager.CheckPasswordAsync`, where the related business rules are enforced.
        var isValidLogin = user is not null
            && user.IsActive
            && await _userManager.CheckPasswordAsync(user, request.Password);

        // Evaluate the next business or validation condition before continuing the workflow.
        if (!isValidLogin)
        {
            // Return HTTP 401 because the authenticated account could not be resolved.
            return Unauthorized(new ApiErrorResponse
            {
                Code = "INVALID_CREDENTIALS",
                Message = "Invalid email or password.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Delegate the create token workflow to `_jwtTokenService.CreateTokenAsync`, where the related business rules are enforced.
        var authResponse = await _jwtTokenService.CreateTokenAsync(user!);

        // Return HTTP 200 with the requested or updated data and the current trace identifier.
        return Ok(
            ApiResponse<AuthResponse>.SuccessResponse(
                authResponse,
                "Login successful.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Returns the identity and role information of the user represented by the
    // current JWT access token.
    //
    // Called by:
    // ASP.NET Core when an incoming request matches the endpoint shown below.
    //
    // Endpoint:
    // - GET /api/auth/me
    // - Requires a valid JWT; administrator controllers additionally require
    //   the Admin role at controller level.
    //
    // Process:
    // 1. Delegates the find by id business operation to
    // `_userManager.FindByIdAsync`, which owns the related domain validation and
    // persistence rules.
    // 2. Delegates the get roles business operation to
    // `_userManager.GetRolesAsync`, which owns the related domain validation and
    // persistence rules.
    //
    // Returns:
    // - HTTP 200 with the requested or updated data wrapped in AutoCare's standard
    // ApiResponse structure.
    // - HTTP 401 when the authenticated user cannot be resolved from the JWT
    // claims.
    [Authorize(AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
    [HttpGet("me")]
    public async Task<ActionResult<ApiResponse<CurrentUserResponse>>> Me()
    {
        // Calculate or resolve `userId` for use by the remaining workflow steps.
        var userId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        // Reject the request when the required identity or text value is missing or blank.
        if (string.IsNullOrWhiteSpace(userId))
        {
            // Return HTTP 401 because the authenticated account could not be resolved.
            return Unauthorized(new ApiErrorResponse
            {
                Code = "UNAUTHENTICATED",
                Message = "Authentication is required.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Delegate the find by id workflow to `_userManager.FindByIdAsync`, where the related business rules are enforced.
        var user = await _userManager.FindByIdAsync(userId);

        // Stop the workflow when the required record or value could not be found.
        if (user is null || !user.IsActive)
        {
            // Return HTTP 401 because the authenticated account could not be resolved.
            return Unauthorized(new ApiErrorResponse
            {
                Code = "UNAUTHENTICATED",
                Message = "User account is unavailable.",
                TraceId = HttpContext.TraceIdentifier
            });
        }

        // Delegate the get roles workflow to `_userManager.GetRolesAsync`, where the related business rules are enforced.
        var roles = await _userManager.GetRolesAsync(user);

        // Build a new `CurrentUserResponse` from the validated values required by this workflow.
        var response = new CurrentUserResponse
        {
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Roles = roles
        };

        // Return HTTP 200 with the requested or updated data and the current trace identifier.
        return Ok(
            ApiResponse<CurrentUserResponse>.SuccessResponse(
                response,
                "Current user retrieved successfully.",
                HttpContext.TraceIdentifier
            )
        );
    }

    // Purpose:
    // Maps internal domain data into the public API response model so persistence-
    // only fields and navigation properties are not exposed accidentally.
    //
    // Called by:
    // Other methods in this controller that reuse this helper (3 call sites).
    //
    // Inputs:
    // - result (EmailOtpAuthenticationResult): Service result containing the
    // failure information that must be mapped to an API response.
    //
    // Process:
    // 1. Copies only API-approved fields and related summary data into a new
    // response object.
    //
    // Returns:
    // - A newly constructed value used by the calling workflow.
    private static Dictionary<string, string[]>
        ToErrors(EmailOtpAuthenticationResult result)
    {
        // Return the completed helper or endpoint result to the calling code.
        return result.Errors.Count == 0
            ? new Dictionary<string, string[]>
            {
                ["request"] = new[] { result.Message }
            }
            : new Dictionary<string, string[]>
            {
                ["request"] = result.Errors.ToArray()
            };
    }
}
