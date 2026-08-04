namespace AutoCare.Services;

// Type overview:
// Defines registration and password-reset operations based on emailed one-time verification
// codes.
// Implementations should keep HTTP concerns in controllers and return stable domain results for
// expected business-rule failures.
public interface IEmailOtpAuthenticationService
{
    // Purpose:
    // Validates a customer registration request, creates an email-verification challenge, and
    // sends the initial one-time code without creating the account yet.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IEmailOtpAuthenticationService contract; normally implemented by
    // EmailOtpAuthenticationService.
    //
    // Inputs:
    // - registration: The registration value required by this operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<EmailOtpAuthenticationResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<EmailOtpAuthenticationResult> StartCustomerRegistrationAsync(
        PendingCustomerRegistration registration,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Issues and emails a replacement code for an existing registration challenge while
    // enforcing resend limits and expiry rules.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IEmailOtpAuthenticationService contract; normally implemented by
    // EmailOtpAuthenticationService.
    //
    // Inputs:
    // - challengeId: The unique identifier of the challenge record involved in the operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<EmailOtpAuthenticationResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<EmailOtpAuthenticationResult> ResendRegistrationCodeAsync(
        Guid challengeId,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Verifies a registration code, creates the Identity customer account and profile,
    // assigns the Customer role, and completes the challenge.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IEmailOtpAuthenticationService contract; normally implemented by
    // EmailOtpAuthenticationService.
    //
    // Inputs:
    // - challengeId: The unique identifier of the challenge record involved in the operation.
    // - code: The one-time verification code or stable application code used by the workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<EmailOtpAuthenticationResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<EmailOtpAuthenticationResult> ConfirmCustomerRegistrationAsync(
        Guid challengeId,
        string code,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Creates a password-reset challenge and sends a code while avoiding account-enumeration
    // disclosures.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IEmailOtpAuthenticationService contract; normally implemented by
    // EmailOtpAuthenticationService.
    //
    // Inputs:
    // - email: The email address or message value used by the authentication or email
    // workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<EmailOtpAuthenticationResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<EmailOtpAuthenticationResult> StartPasswordResetAsync(
        string email,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Issues a replacement password-reset code while preserving the same non-disclosure and
    // throttling behavior.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IEmailOtpAuthenticationService contract; normally implemented by
    // EmailOtpAuthenticationService.
    //
    // Inputs:
    // - challengeId: The unique identifier of the challenge record involved in the operation.
    // - email: The email address or message value used by the authentication or email
    // workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<EmailOtpAuthenticationResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<EmailOtpAuthenticationResult> ResendPasswordResetCodeAsync(
        Guid challengeId,
        string email,
        CancellationToken cancellationToken = default
    );

    // Purpose:
    // Verifies the password-reset code, validates the new password, resets the Identity
    // password, and completes the challenge.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // IEmailOtpAuthenticationService contract; normally implemented by
    // EmailOtpAuthenticationService.
    //
    // Inputs:
    // - challengeId: The unique identifier of the challenge record involved in the operation.
    // - email: The email address or message value used by the authentication or email
    // workflow.
    // - code: The one-time verification code or stable application code used by the workflow.
    // - newPassword: The new password value required by this operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - A Task<EmailOtpAuthenticationResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task<EmailOtpAuthenticationResult> ResetPasswordAsync(
        Guid challengeId,
        string email,
        string code,
        string newPassword,
        CancellationToken cancellationToken = default
    );
}

// Type overview:
// Groups application data or behavior used by the AutoCare service layer.
public sealed class PendingCustomerRegistration
{
    // Contains the full name value used or returned by this service-layer type.
    public string FullName { get; init; } = string.Empty;

    // Contains the email value used or returned by this service-layer type.
    public string Email { get; init; } = string.Empty;

    // Contains the phone number value used or returned by this service-layer type.
    public string PhoneNumber { get; init; } = string.Empty;

    // Contains the password value used or returned by this service-layer type.
    public string Password { get; init; } = string.Empty;
}

// Type overview:
// Represents the outcome of the email otp authentication workflow without using exceptions
// for expected business failures.
public sealed class EmailOtpAuthenticationResult
{
    // Indicates whether the operation completed successfully and a usable result value is available.
    public bool Succeeded { get; init; }

    // Contains the unique identifier for the related challenge.
    public Guid? ChallengeId { get; init; }

    // Contains the expires at timestamp used by the workflow.
    public DateTimeOffset? ExpiresAt { get; init; }

    // Contains the authenticated application user ID used by media authorization checks.
    public string? UserId { get; init; }

    // Contains the message value used or returned by this service-layer type.
    public string Message { get; init; } = string.Empty;

    // Contains validation or Identity error messages suitable for returning to the caller.
    public IReadOnlyList<string> Errors { get; init; } = Array.Empty<string>();

    // Purpose:
    // Creates a successful operation result containing the completed workflow value and a
    // no-failure status.
    //
    // Called by:
    // Other service methods that need to construct a consistent EmailOtpAuthenticationResult
    // outcome.
    //
    // Inputs:
    // - challengeId: The unique identifier of the challenge record involved in the operation.
    // - expiresAt: The expires at date or time value used by the workflow.
    // - message: The message value required by this operation.
    // - userId: The authenticated application user ID used for ownership, authorization, or
    // audit attribution.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A EmailOtpAuthenticationResult representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    public static EmailOtpAuthenticationResult Success(
        Guid? challengeId,
        DateTimeOffset? expiresAt,
        string message,
        string? userId = null
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new EmailOtpAuthenticationResult
        {
            Succeeded = true,
            ChallengeId = challengeId,
            ExpiresAt = expiresAt,
            UserId = userId,
            Message = message
        };
    }

    // Purpose:
    // Creates a failed authentication result containing the supplied stable failure code and
    // optional validation details.
    //
    // Called by:
    // Other service methods that need to construct a consistent EmailOtpAuthenticationResult
    // outcome.
    //
    // Inputs:
    // - message: The message value required by this operation.
    // - errors: The errors value required by this operation.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A EmailOtpAuthenticationResult representing either the successful workflow value or a
    // stable expected failure.
    //
    // Expected failure cases:
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    public static EmailOtpAuthenticationResult Failure(
        string message,
        params string[] errors
    )
    {
        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return new EmailOtpAuthenticationResult
        {
            Succeeded = false,
            Message = message,
            Errors = errors
        };
    }
}
