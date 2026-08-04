using AutoCare.Common.Constants;
using AutoCare.Configuration;
using AutoCare.Data;
using AutoCare.Models;
using AutoCare.Models.Enums;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;

namespace AutoCare.Services;

// Type overview:
// Coordinates email-based one-time-password challenges for customer registration and password
// reset, including throttling, hashing, verification, Identity updates, and transactional
// email delivery.
public sealed class EmailOtpAuthenticationService
    : IEmailOtpAuthenticationService
{
    private readonly ApplicationDbContext _context;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly ITransactionalEmailSender _emailSender;
    private readonly EmailOtpOptions _otpOptions;
    private readonly SmtpEmailOptions _smtpOptions;
    private readonly ILogger<EmailOtpAuthenticationService> _logger;

    // Purpose:
    // Initializes EmailOtpAuthenticationService and retains the injected dependencies
    // required to perform its work. Coordinates email-based one-time-password challenges for
    // customer registration and password reset, including throttling, hashing, verification,
    // Identity updates, and transactional email delivery.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates EmailOtpAuthenticationService.
    //
    // Inputs:
    // - context: The Entity Framework Core database context used for AutoCare queries and
    // persistence.
    // - userManager: The Identity user whose account or response data is being processed.
    // - emailSender: The email address or message value used by the authentication or email
    // workflow.
    // - otpOptions: The strongly typed configuration values supplied by ASP.NET Core options.
    // - smtpOptions: The strongly typed configuration values supplied by ASP.NET Core
    // options.
    // - logger: An injected application abstraction responsible for the related workflow or
    // external integration.
    //
    // Process:
    // 1. Stores dependencies supplied by ASP.NET Core dependency injection so later
    // operations can reuse the configured database, Identity, notification, email, logging,
    // or storage components.
    // 2. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    //
    // Returns:
    // - A fully initialized EmailOtpAuthenticationService instance ready to execute service
    // operations.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public EmailOtpAuthenticationService(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        ITransactionalEmailSender emailSender,
        IOptions<EmailOtpOptions> otpOptions,
        IOptions<SmtpEmailOptions> smtpOptions,
        ILogger<EmailOtpAuthenticationService> logger
    )
    {
        // Step: Retain the injected context dependency so later operations can reuse the
        // configured component.
        _context = context;
        // Step: Retain the injected user manager dependency so later operations can reuse the
        // configured component.
        _userManager = userManager;
        // Step: Retain the injected email sender dependency so later operations can reuse the
        // configured component.
        _emailSender = emailSender;
        _otpOptions = otpOptions.Value;
        _smtpOptions = smtpOptions.Value;
        // Step: Retain the injected logger dependency so later operations can reuse the
        // configured component.
        _logger = logger;
    }

    // Purpose:
    // Validates a customer registration request, creates an email-verification challenge, and
    // sends the initial one-time code without creating the account yet.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IEmailOtpAuthenticationService abstraction.
    //
    // Inputs:
    // - registration: The registration value required by this operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<EmailOtpAuthenticationResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    public async Task<EmailOtpAuthenticationResult>
        StartCustomerRegistrationAsync(
            PendingCustomerRegistration registration,
            CancellationToken cancellationToken = default
        )
    {
        if (!CanSendCodes())
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return EmailOtpAuthenticationResult.Failure(
                "Email verification is temporarily unavailable. Please try again later."
            );
        }

        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var email = NormalizeEmail(registration.Email);
        var candidate = new ApplicationUser
        {
            FullName = registration.FullName.Trim(),
            UserName = email,
            Email = email,
            PhoneNumber = registration.PhoneNumber.Trim(),
            IsActive = true
        };

        var identityErrors = await ValidateNewUserAsync(
            candidate,
            registration.Password
        );

        if (identityErrors.Count > 0)
        {
            // Step: Load the Identity account using the supplied identifier before applying
            // account or role rules.
            return EmailOtpAuthenticationResult.Failure(
                // Step: Load the Identity account using the supplied identifier before
                // applying account or role rules.
                "Registration details could not be accepted.",
                // Step: Load the Identity account using the supplied identifier before
                // applying account or role rules.
                identityErrors.ToArray()
            );
        }

        // Step: Load the Identity account using the supplied identifier before applying
        // account or role rules.
        var existingUser = await _userManager.FindByEmailAsync(email);

        if (existingUser is not null)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return EmailOtpAuthenticationResult.Failure(
                "An account with this email address already exists."
            );
        }

        var passwordHash = _userManager.PasswordHasher.HashPassword(
            candidate,
            registration.Password
        );

        return await CreateAndSendChallengeAsync(
            EmailOtpPurpose.Registration,
            email,
            userId: null,
            pendingFullName: candidate.FullName,
            pendingPhoneNumber: candidate.PhoneNumber,
            pendingPasswordHash: passwordHash,
            cancellationToken
        );
    }

    // Purpose:
    // Issues and emails a replacement code for an existing registration challenge while
    // enforcing resend limits and expiry rules.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IEmailOtpAuthenticationService abstraction.
    //
    // Inputs:
    // - challengeId: The unique identifier of the challenge record involved in the operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<EmailOtpAuthenticationResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    public async Task<EmailOtpAuthenticationResult>
        ResendRegistrationCodeAsync(
            Guid challengeId,
            CancellationToken cancellationToken = default
        )
    {
        return await ResendCodeAsync(
            challengeId,
            EmailOtpPurpose.Registration,
            email: null,
            cancellationToken
        );
    }

    // Purpose:
    // Verifies a registration code, creates the Identity customer account and profile,
    // assigns the Customer role, and completes the challenge.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IEmailOtpAuthenticationService abstraction.
    //
    // Inputs:
    // - challengeId: The unique identifier of the challenge record involved in the operation.
    // - code: The one-time verification code or stable application code used by the workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    // 2. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 3. Starts a database transaction when several related changes must either all succeed
    // or all roll back.
    // 4. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 5. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 6. Commits the transaction only after all related database operations complete
    // successfully.
    // 7. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 8. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<EmailOtpAuthenticationResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    public async Task<EmailOtpAuthenticationResult>
        ConfirmCustomerRegistrationAsync(
            Guid challengeId,
            string code,
            CancellationToken cancellationToken = default
        )
    {
        if (!CanSendCodes())
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return EmailOtpAuthenticationResult.Failure(
                "Email verification is temporarily unavailable. Please try again later."
            );
        }

        var verification = await ValidateCodeAsync(
            challengeId,
            EmailOtpPurpose.Registration,
            email: null,
            code,
            cancellationToken
        );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (!verification.Succeeded || verification.Challenge is null)
        {
            return verification.Result;
        }

        var challenge = verification.Challenge;

        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(challenge.PendingFullName) ||
            string.IsNullOrWhiteSpace(challenge.PendingPhoneNumber) ||
            string.IsNullOrWhiteSpace(challenge.PendingPasswordHash))
        {
            // Step: Begin a database transaction so all related state changes succeed or roll
            // back together.
            return EmailOtpAuthenticationResult.Failure(
                // Step: Begin a database transaction so all related state changes succeed or
                // roll back together.
                "This registration request is incomplete. Start registration again."
            );
        }

        // Step: Begin a database transaction so all related state changes succeed or roll
        // back together.
        await using var transaction = await _context.Database
            .BeginTransactionAsync(cancellationToken);

        // Step: Load the Identity account using the supplied identifier before applying
        // account or role rules.
        try
        {
            // Step: Load the Identity account using the supplied identifier before applying
            // account or role rules.
            var existingUser = await _userManager.FindByEmailAsync(
                challenge.Email
            );

            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            if (existingUser is not null)
            {
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                challenge.ConsumedAt = DateTimeOffset.UtcNow;
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                challenge.UpdatedAt = DateTimeOffset.UtcNow;

                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                await _context.SaveChangesAsync(cancellationToken);
                // Step: Commit the transaction only after every related database operation
                // has completed successfully.
                await transaction.CommitAsync(cancellationToken);

                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return EmailOtpAuthenticationResult.Failure(
                    "An account with this email address already exists."
                );
            }

            var user = new ApplicationUser
            {
                FullName = challenge.PendingFullName,
                UserName = challenge.Email,
                Email = challenge.Email,
                EmailConfirmed = true,
                // Step: Create the validated staff or customer account through ASP.NET Core
                // Identity so password hashing and account rules are applied centrally.
                PhoneNumber = challenge.PendingPhoneNumber,
                // Step: Create the validated staff or customer account through ASP.NET Core
                // Identity so password hashing and account rules are applied centrally.
                PasswordHash = challenge.PendingPasswordHash,
                // Step: Create the validated staff or customer account through ASP.NET Core
                // Identity so password hashing and account rules are applied centrally.
                IsActive = true,
                // Step: Create the validated staff or customer account through ASP.NET Core
                // Identity so password hashing and account rules are applied centrally.
                CreatedAt = DateTimeOffset.UtcNow,
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                UpdatedAt = DateTimeOffset.UtcNow
            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            };

            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            var createResult = await _userManager.CreateAsync(user);

            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            if (!createResult.Succeeded)
            {
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                await transaction.RollbackAsync(cancellationToken);

                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return EmailOtpAuthenticationResult.Failure(
                    // Step: Assign the canonical application role through ASP.NET Core
                    // Identity after account creation or role validation succeeds.
                    "The account could not be created.",
                    // Step: Assign the canonical application role through ASP.NET Core
                    // Identity after account creation or role validation succeeds.
                    createResult.Errors
                        .Select(error => error.Description)
                        .ToArray()
                );
            }

            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            var roleResult = await _userManager.AddToRoleAsync(
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                user,
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                AppRoles.Customer
            );

            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            if (!roleResult.Succeeded)
            {
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                await transaction.RollbackAsync(cancellationToken);

                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return EmailOtpAuthenticationResult.Failure(
                    "The account could not be assigned the customer role.",
                    roleResult.Errors
                        .Select(error => error.Description)
                        .ToArray()
                );
            }

            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            challenge.ConsumedAt = DateTimeOffset.UtcNow;
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            challenge.UpdatedAt = DateTimeOffset.UtcNow;

            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            await _context.SaveChangesAsync(cancellationToken);
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Customer account {UserId} was created after email OTP confirmation.",
                user.Id
            );

            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return EmailOtpAuthenticationResult.Success(
                challengeId: null,
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                expiresAt: null,
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                message: "Email verified and customer account created.",
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                userId: user.Id
            );
        }
        // Step: Roll back the transaction so a partial workflow change is not left in the
        // database.
        catch (Exception exception)
        {
            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            await transaction.RollbackAsync(cancellationToken);

            _logger.LogError(
                exception,
                "Could not complete registration for OTP challenge {ChallengeId}.",
                challengeId
            );

            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return EmailOtpAuthenticationResult.Failure(
                "The account could not be created. Please try again."
            );
        }
    }

    // Purpose:
    // Creates a password-reset challenge and sends a code while avoiding account-enumeration
    // disclosures.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IEmailOtpAuthenticationService abstraction.
    //
    // Inputs:
    // - email: The email address or message value used by the authentication or email
    // workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    // 3. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 4. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<EmailOtpAuthenticationResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    public async Task<EmailOtpAuthenticationResult>
        StartPasswordResetAsync(
            string email,
            CancellationToken cancellationToken = default
        )
    {
        // Step: Load the Identity account using the supplied identifier before applying
        // account or role rules.
        var normalizedEmail = NormalizeEmail(email);
        // Step: Load the Identity account using the supplied identifier before applying
        // account or role rules.
        var user = await _userManager.FindByEmailAsync(normalizedEmail);

        // Do not disclose whether an account exists. A random challenge ID is
        // returned for unavailable accounts so the browser follows the same flow.
        if (user is null || !user.IsActive)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return EmailOtpAuthenticationResult.Success(
                Guid.NewGuid(),
                DateTimeOffset.UtcNow.AddMinutes(_otpOptions.ExpiryMinutes),
                "If an active account exists for that email address, a verification code has been sent."
            );
        }

        if (!CanSendCodes())
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return EmailOtpAuthenticationResult.Failure(
                "Email verification is temporarily unavailable. Please try again later."
            );
        }

        var result = await CreateAndSendChallengeAsync(
            EmailOtpPurpose.PasswordReset,
            normalizedEmail,
            user.Id,
            pendingFullName: null,
            pendingPhoneNumber: null,
            pendingPasswordHash: null,
            cancellationToken
        );

        // Step: Return the stable failure reported by the delegated operation instead of
        // continuing with incomplete data.
        if (!result.Succeeded)
        {
            return result;
        }

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return EmailOtpAuthenticationResult.Success(
            result.ChallengeId,
            result.ExpiresAt,
            "If an active account exists for that email address, a verification code has been sent."
        );
    }

    // Purpose:
    // Issues a replacement password-reset code while preserving the same non-disclosure and
    // throttling behavior.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IEmailOtpAuthenticationService abstraction.
    //
    // Inputs:
    // - challengeId: The unique identifier of the challenge record involved in the operation.
    // - email: The email address or message value used by the authentication or email
    // workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<EmailOtpAuthenticationResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    public async Task<EmailOtpAuthenticationResult>
        ResendPasswordResetCodeAsync(
            Guid challengeId,
            string email,
            CancellationToken cancellationToken = default
        )
    {
        return await ResendCodeAsync(
            challengeId,
            EmailOtpPurpose.PasswordReset,
            NormalizeEmail(email),
            cancellationToken
        );
    }

    // Purpose:
    // Verifies the password-reset code, validates the new password, resets the Identity
    // password, and completes the challenge.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IEmailOtpAuthenticationService abstraction.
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
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    // 3. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 4. Starts a database transaction when several related changes must either all succeed
    // or all roll back.
    // 5. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 6. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 7. Commits the transaction only after all related database operations complete
    // successfully.
    // 8. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    //
    // Returns:
    // - A Task<EmailOtpAuthenticationResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    public async Task<EmailOtpAuthenticationResult>
        ResetPasswordAsync(
            Guid challengeId,
            string email,
            string code,
            string newPassword,
            CancellationToken cancellationToken = default
        )
    {
        if (!CanSendCodes())
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return EmailOtpAuthenticationResult.Failure(
                "Email verification is temporarily unavailable. Please try again later."
            );
        }

        // Step: Normalize the submitted value before uniqueness checks, comparisons, or
        // persistence.
        var normalizedEmail = NormalizeEmail(email);
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var challenge = await _context.EmailOtpChallenges
            .SingleOrDefaultAsync(
                item =>
                    item.EmailOtpChallengeId == challengeId &&
                    item.Purpose == EmailOtpPurpose.PasswordReset,
                cancellationToken
            );

        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (challenge is null ||
            !string.Equals(
                challenge.Email,
                normalizedEmail,
                StringComparison.Ordinal
            ) ||
            // Step: Load the Identity account using the supplied identifier before applying
            // account or role rules.
            string.IsNullOrWhiteSpace(challenge.UserId))
        {
            // Step: Load the Identity account using the supplied identifier before applying
            // account or role rules.
            return EmailOtpAuthenticationResult.Failure(
                // Step: Load the Identity account using the supplied identifier before
                // applying account or role rules.
                "The verification code is invalid or expired. Request a new code."
            );
        }

        // Step: Load the Identity account using the supplied identifier before applying
        // account or role rules.
        var user = await _userManager.FindByIdAsync(challenge.UserId);

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (user is null || !user.IsActive)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return EmailOtpAuthenticationResult.Failure(
                "The verification code is invalid or expired. Request a new code."
            );
        }

        var passwordErrors = await ValidatePasswordAsync(user, newPassword);

        if (passwordErrors.Count > 0)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return EmailOtpAuthenticationResult.Failure(
                "The new password does not meet the password requirements.",
                passwordErrors.ToArray()
            );
        }

        var verification = await ValidateCodeAsync(
            challengeId,
            EmailOtpPurpose.PasswordReset,
            normalizedEmail,
            code,
            cancellationToken
        );

        // Step: Begin a database transaction so all related state changes succeed or roll
        // back together.
        if (!verification.Succeeded || verification.Challenge is null)
        {
            // Step: Begin a database transaction so all related state changes succeed or roll
            // back together.
            return verification.Result;
        }

        // Step: Begin a database transaction so all related state changes succeed or roll
        // back together.
        await using var transaction = await _context.Database
            .BeginTransactionAsync(cancellationToken);

        // Step: Reset the password through ASP.NET Core Identity using a generated reset
        // token and the validated new password.
        try
        {
            // Step: Reset the password through ASP.NET Core Identity using a generated reset
            // token and the validated new password.
            var resetToken = await _userManager.GeneratePasswordResetTokenAsync(
                // Step: Reset the password through ASP.NET Core Identity using a generated
                // reset token and the validated new password.
                user
            );

            // Step: Reset the password through ASP.NET Core Identity using a generated reset
            // token and the validated new password.
            var resetResult = await _userManager.ResetPasswordAsync(
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                user,
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                resetToken,
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                newPassword
            );

            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            if (!resetResult.Succeeded)
            {
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                await transaction.RollbackAsync(cancellationToken);

                // Step: Return a stable service outcome that the caller can translate without
                // depending on exception text.
                return EmailOtpAuthenticationResult.Failure(
                    "The password could not be reset.",
                    resetResult.Errors
                        .Select(error => error.Description)
                        .ToArray()
                );
            }

            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            verification.Challenge.ConsumedAt = DateTimeOffset.UtcNow;
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            verification.Challenge.UpdatedAt = DateTimeOffset.UtcNow;

            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            await _context.SaveChangesAsync(cancellationToken);
            // Step: Commit the transaction only after every related database operation has
            // completed successfully.
            await transaction.CommitAsync(cancellationToken);

            _logger.LogInformation(
                "Password was reset through an email OTP for user {UserId}.",
                user.Id
            );

            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return EmailOtpAuthenticationResult.Success(
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                challengeId: null,
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                expiresAt: null,
                // Step: Roll back the transaction so a partial workflow change is not left in
                // the database.
                message: "Password reset completed."
            );
        }
        // Step: Roll back the transaction so a partial workflow change is not left in the
        // database.
        catch (Exception exception)
        {
            // Step: Roll back the transaction so a partial workflow change is not left in the
            // database.
            await transaction.RollbackAsync(cancellationToken);

            _logger.LogError(
                exception,
                "Could not complete password reset for OTP challenge {ChallengeId}.",
                challengeId
            );

            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return EmailOtpAuthenticationResult.Failure(
                "The password could not be reset. Please try again."
            );
        }
    }

    // Purpose:
    // Creates or refreshes an OTP challenge, hashes the generated code, stores expiry and
    // throttling metadata, and sends the code by email.
    //
    // Called by:
    // Other methods inside EmailOtpAuthenticationService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - purpose: The purpose value required by this operation.
    // - email: The email address or message value used by the authentication or email
    // workflow.
    // - userId: The authenticated application user ID used for ownership, authorization, or
    // audit attribution.
    // - pendingFullName: The pending full name value required by this operation.
    // - pendingPhoneNumber: The pending phone number value required by this operation.
    // - pendingPasswordHash: The pending password hash value required by this operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Uses the transactional email abstraction to deliver the required message without
    // coupling the workflow to SMTP implementation details.
    // 4. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 5. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<EmailOtpAuthenticationResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    private async Task<EmailOtpAuthenticationResult>
        CreateAndSendChallengeAsync(
            EmailOtpPurpose purpose,
            string email,
            string? userId,
            string? pendingFullName,
            string? pendingPhoneNumber,
            string? pendingPasswordHash,
            CancellationToken cancellationToken
        )
    {
        var now = DateTimeOffset.UtcNow;
        var earliestAllowed = now.AddHours(-1);

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var sendsInLastHour = await _context.EmailOtpChallenges
            .CountAsync(
                item =>
                    item.Purpose == purpose &&
                    item.Email == email &&
                    item.CreatedAt >= earliestAllowed,
                cancellationToken
            );

        if (sendsInLastHour >= _otpOptions.MaxSendsPerHour)
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return EmailOtpAuthenticationResult.Failure(
                "Too many verification codes were requested. Please wait before trying again."
            );
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var previousChallenges = await _context.EmailOtpChallenges
            .Where(
                item =>
                    item.Purpose == purpose &&
                    item.Email == email &&
                    item.ConsumedAt == null
            )
            .ToListAsync(cancellationToken);

        foreach (var previousChallenge in previousChallenges)
        {
            previousChallenge.ConsumedAt = now;
            previousChallenge.UpdatedAt = now;
        }

        var challenge = new EmailOtpChallenge
        {
            Purpose = purpose,
            Email = email,
            UserId = userId,
            ExpiresAt = now.AddMinutes(_otpOptions.ExpiryMinutes),
            LastSentAt = now,
            // Step: Generate a cryptographically secure one-time code for the current
            // authentication challenge.
            CreatedAt = now,
            // Step: Generate a cryptographically secure one-time code for the current
            // authentication challenge.
            UpdatedAt = now,
            // Step: Generate a cryptographically secure one-time code for the current
            // authentication challenge.
            PendingFullName = pendingFullName,
            // Step: Add the new entity to Entity Framework change tracking so it will be
            // inserted during the next save.
            PendingPhoneNumber = pendingPhoneNumber,
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            PendingPasswordHash = pendingPasswordHash
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        };

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        var code = GenerateCode();
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        challenge.CodeHash = HashCode(challenge, code);

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        _context.EmailOtpChallenges.Add(challenge);
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        // Step: Send the transactional email only after challenge or message data has been
        // prepared and persisted as required.
        try
        {
            // Step: Send the transactional email only after challenge or message data has
            // been prepared and persisted as required.
            await SendCodeEmailAsync(
                email,
                purpose,
                // Step: Mark the entity for removal as part of the current database unit of
                // work.
                code,
                // Step: Persist the validated entity changes through the current Entity
                // Framework unit of work.
                challenge.ExpiresAt,
                // Step: Persist the validated entity changes through the current Entity
                // Framework unit of work.
                cancellationToken
            );
        }
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        catch
        {
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            _context.EmailOtpChallenges.Remove(challenge);
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            await _context.SaveChangesAsync(cancellationToken);

            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return EmailOtpAuthenticationResult.Failure(
                "The verification email could not be sent. Please try again later."
            );
        }

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return EmailOtpAuthenticationResult.Success(
            challenge.EmailOtpChallengeId,
            challenge.ExpiresAt,
            "Verification code sent."
        );
    }

    // Purpose:
    // Validates an existing challenge and sends a replacement OTP when resend timing and
    // attempt limits allow it.
    //
    // Called by:
    // Other methods inside EmailOtpAuthenticationService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - challengeId: The unique identifier of the challenge record involved in the operation.
    // - purpose: The purpose value required by this operation.
    // - email: The email address or message value used by the authentication or email
    // workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Uses the transactional email abstraction to deliver the required message without
    // coupling the workflow to SMTP implementation details.
    // 4. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 5. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A Task<EmailOtpAuthenticationResult> representing either the successful workflow
    // value or a stable expected failure.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    private async Task<EmailOtpAuthenticationResult>
        ResendCodeAsync(
            Guid challengeId,
            EmailOtpPurpose purpose,
            string? email,
            CancellationToken cancellationToken
        )
    {
        if (!CanSendCodes())
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return EmailOtpAuthenticationResult.Failure(
                "Email verification is temporarily unavailable. Please try again later."
            );
        }

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var challenge = await _context.EmailOtpChallenges
            .SingleOrDefaultAsync(
                item =>
                    item.EmailOtpChallengeId == challengeId &&
                    item.Purpose == purpose,
                cancellationToken
            );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (challenge is null ||
            challenge.ConsumedAt is not null ||
            (email is not null &&
             !string.Equals(
                 challenge.Email,
                 email,
                 StringComparison.Ordinal
             )))
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return EmailOtpAuthenticationResult.Failure(
                "This verification request is no longer available. Request a new code."
            );
        }

        var now = DateTimeOffset.UtcNow;
        var earliestAllowed = now.AddHours(-1);

        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var sendsInLastHour = await _context.EmailOtpChallenges
            .CountAsync(
                item =>
                    item.Purpose == purpose &&
                    item.Email == challenge.Email &&
                    item.CreatedAt >= earliestAllowed,
                cancellationToken
            );

        if (sendsInLastHour >= _otpOptions.MaxSendsPerHour ||
            // Step: Generate a cryptographically secure one-time code for the current
            // authentication challenge.
            challenge.SendCount >= _otpOptions.MaxSendsPerHour)
        {
            // Step: Generate a cryptographically secure one-time code for the current
            // authentication challenge.
            return EmailOtpAuthenticationResult.Failure(
                // Step: Generate a cryptographically secure one-time code for the current
                // authentication challenge.
                "Too many verification codes were requested. Please wait before trying again."
            );
        }

        // Step: Generate a cryptographically secure one-time code for the current
        // authentication challenge.
        var code = GenerateCode();

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        challenge.CodeHash = HashCode(challenge, code);
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        challenge.ExpiresAt = now.AddMinutes(_otpOptions.ExpiryMinutes);
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        challenge.AttemptCount = 0;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        challenge.SendCount++;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        challenge.LastSentAt = now;
        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        challenge.UpdatedAt = now;

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        await _context.SaveChangesAsync(cancellationToken);

        // Step: Send the transactional email only after challenge or message data has been
        // prepared and persisted as required.
        try
        {
            // Step: Send the transactional email only after challenge or message data has
            // been prepared and persisted as required.
            await SendCodeEmailAsync(
                challenge.Email,
                purpose,
                code,
                challenge.ExpiresAt,
                cancellationToken
            );
        }
        catch
        {
            // Step: Return a stable service outcome that the caller can translate without
            // depending on exception text.
            return EmailOtpAuthenticationResult.Failure(
                "The verification email could not be sent. Please try again later."
            );
        }

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return EmailOtpAuthenticationResult.Success(
            challenge.EmailOtpChallengeId,
            challenge.ExpiresAt,
            "A new verification code has been sent."
        );
    }

    // Purpose:
    // Validates challenge purpose, expiry, attempt limits, and the submitted code hash before
    // returning a verification outcome.
    //
    // Called by:
    // Other methods inside EmailOtpAuthenticationService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - challengeId: The unique identifier of the challenge record involved in the operation.
    // - purpose: The purpose value required by this operation.
    // - email: The email address or message value used by the authentication or email
    // workflow.
    // - code: The one-time verification code or stable application code used by the workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Queries the required entities through Entity Framework Core using ownership, status,
    // role, and relationship filters appropriate to the workflow.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Persists the validated entity changes through the current Entity Framework unit of
    // work.
    // 4. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous CodeVerification value used by the calling controller, background
    // task, or service.
    //
    // Expected failure cases:
    // - A required record does not exist, is inactive, or is outside the caller’s ownership
    // or assignment scope.
    // - Database constraint, concurrency, or persistence failures may propagate to the
    // controller or global error handler unless converted locally.
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    private async Task<CodeVerification>
        ValidateCodeAsync(
            Guid challengeId,
            EmailOtpPurpose purpose,
            string? email,
            string code,
            CancellationToken cancellationToken
        )
    {
        // Step: Query the required database records using the ownership, status, and
        // relationship filters defined by this workflow.
        var challenge = await _context.EmailOtpChallenges
            .SingleOrDefaultAsync(
                item =>
                    item.EmailOtpChallengeId == challengeId &&
                    item.Purpose == purpose,
                cancellationToken
            );

        // Step: Stop the workflow when a required record or value is unavailable within the
        // permitted scope.
        if (challenge is null ||
            challenge.ConsumedAt is not null ||
            (email is not null &&
             !string.Equals(
                 challenge.Email,
                 email,
                 StringComparison.Ordinal
             )))
        {
            return CodeVerification.Fail(
                "The verification code is invalid or expired. Request a new code."
            );
        }

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        var now = DateTimeOffset.UtcNow;

        // Step: Persist the validated entity changes through the current Entity Framework
        // unit of work.
        if (challenge.ExpiresAt <= now ||
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            challenge.AttemptCount >= _otpOptions.MaxVerificationAttempts)
        {
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            challenge.ConsumedAt = now;
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            challenge.UpdatedAt = now;
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            await _context.SaveChangesAsync(cancellationToken);

            return CodeVerification.Fail(
                "The verification code is invalid or expired. Request a new code."
            );
        }

        if (!CodeMatches(challenge, code))
        {
            challenge.AttemptCount++;
            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            challenge.UpdatedAt = now;

            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            if (challenge.AttemptCount >= _otpOptions.MaxVerificationAttempts)
            {
                // Step: Persist the validated entity changes through the current Entity
                // Framework unit of work.
                challenge.ConsumedAt = now;
            }

            // Step: Persist the validated entity changes through the current Entity Framework
            // unit of work.
            await _context.SaveChangesAsync(cancellationToken);

            return CodeVerification.Fail(
                challenge.ConsumedAt is not null
                    ? "Too many incorrect codes were entered. Request a new code."
                    : "The verification code is incorrect."
            );
        }

        // Step: Return a stable service outcome that the caller can translate without
        // depending on exception text.
        return CodeVerification.Success(challenge);
    }

    // Purpose:
    // Checks that the requested registration email and profile data can be used for a new
    // customer account.
    //
    // Called by:
    // Other methods inside EmailOtpAuthenticationService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - user: The Identity user whose account or response data is being processed.
    // - password: The password value required by this operation.
    //
    // Process:
    // 1. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 4. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous List<string> value used by the calling controller, background task,
    // or service.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private async Task<List<string>> ValidateNewUserAsync(
        ApplicationUser user,
        string password
    )
    {
        var errors = new List<string>();

        foreach (var validator in _userManager.UserValidators)
        {
            var result = await validator.ValidateAsync(_userManager, user);

            // Step: Return the stable failure reported by the delegated operation instead of
            // continuing with incomplete data.
            if (!result.Succeeded)
            {
                errors.AddRange(
                    result.Errors.Select(error => error.Description)
                );
            }
        }

        errors.AddRange(await ValidatePasswordAsync(user, password));

        return errors
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    // Purpose:
    // Runs the configured Identity password validators against the proposed new password.
    //
    // Called by:
    // Other methods inside EmailOtpAuthenticationService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - user: The Identity user whose account or response data is being processed.
    // - password: The password value required by this operation.
    //
    // Process:
    // 1. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Maps entities and related values into the DTO or result shape expected by the
    // caller.
    // 4. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous List<string> value used by the calling controller, background task,
    // or service.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private async Task<List<string>> ValidatePasswordAsync(
        ApplicationUser user,
        string password
    )
    {
        var errors = new List<string>();

        foreach (var validator in _userManager.PasswordValidators)
        {
            var result = await validator.ValidateAsync(
                _userManager,
                user,
                password
            );

            // Step: Return the stable failure reported by the delegated operation instead of
            // continuing with incomplete data.
            if (!result.Succeeded)
            {
                errors.AddRange(
                    result.Errors.Select(error => error.Description)
                );
            }
        }

        return errors
            .Distinct(StringComparer.Ordinal)
            .ToList();
    }

    // Purpose:
    // Builds and sends the transactional OTP email for registration or password reset.
    //
    // Called by:
    // Other methods inside EmailOtpAuthenticationService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - email: The email address or message value used by the authentication or email
    // workflow.
    // - purpose: The purpose value required by this operation.
    // - code: The one-time verification code or stable application code used by the workflow.
    // - expiresAt: The expires at date or time value used by the workflow.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Uses the transactional email abstraction to deliver the required message without
    // coupling the workflow to SMTP implementation details.
    //
    // Returns:
    // - Completion when the operation has finished; state changes are visible through the
    // shared unit of work or external integration.
    //
    // Expected failure cases:
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    private async Task SendCodeEmailAsync(
        string email,
        EmailOtpPurpose purpose,
        string code,
        DateTimeOffset expiresAt,
        CancellationToken cancellationToken
    )
    {
        var actionText = purpose == EmailOtpPurpose.Registration
            ? "confirm your AutoCare customer account"
            : "reset your AutoCare password";

        var subject = purpose == EmailOtpPurpose.Registration
            ? "AutoCare account verification code"
            : "AutoCare password reset code";

        var safeCode = HtmlEncoder.Default.Encode(code);
        var expiresText = expiresAt.ToLocalTime().ToString("h:mm tt");

        var htmlBody = $"""
            <div style="font-family:Arial,sans-serif;line-height:1.5;color:#17213a">
                <h2>AutoCare verification code</h2>
                <p>Use this code to {actionText}:</p>
                <p style="font-size:28px;font-weight:700;letter-spacing:6px;margin:22px 0">{safeCode}</p>
                <p>This code expires at {HtmlEncoder.Default.Encode(expiresText)} and can be used once.</p>
                <p>If you did not request this code, you can ignore this email.</p>
            </div>
            """;

        // Step: Send the transactional email only after challenge or message data has been
        // prepared and persisted as required.
        var plainTextBody =
            // Step: Send the transactional email only after challenge or message data has
            // been prepared and persisted as required.
            $"Your AutoCare verification code is: {code}{Environment.NewLine}{Environment.NewLine}" +
            // Step: Send the transactional email only after challenge or message data has
            // been prepared and persisted as required.
            $"Use it to {actionText}. It expires at {expiresText}. " +
            // Step: Send the transactional email only after challenge or message data has
            // been prepared and persisted as required.
            "If you did not request this code, you can ignore this email.";

        // Step: Send the transactional email only after challenge or message data has been
        // prepared and persisted as required.
        await _emailSender.SendAsync(
            email,
            subject,
            htmlBody,
            plainTextBody,
            cancellationToken
        );
    }

    // Purpose:
    // Determines whether the challenge has remaining send attempts under the configured
    // limit.
    //
    // Called by:
    // Other methods inside EmailOtpAuthenticationService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - None; required context comes from injected dependencies or the current service state.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A bool used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private bool CanSendCodes()
    {
        return _otpOptions.HasValidConfiguration() &&
            _smtpOptions.HasValidConfiguration();
    }

    // Purpose:
    // Generates a cryptographically secure numeric one-time code of the configured length.
    //
    // Called by:
    // Other methods inside EmailOtpAuthenticationService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - None; required context comes from injected dependencies or the current service state.
    //
    // Process:
    // 1. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A string used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private string GenerateCode()
    {
        var upperExclusive = (int)Math.Pow(10, _otpOptions.CodeLength);

        return RandomNumberGenerator
            .GetInt32(upperExclusive)
            .ToString($"D{_otpOptions.CodeLength}");
    }

    // Purpose:
    // Creates the HMAC hash stored for an OTP so the plaintext code is never persisted.
    //
    // Called by:
    // Other methods inside EmailOtpAuthenticationService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - challenge: The challenge value required by this operation.
    // - code: The one-time verification code or stable application code used by the workflow.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A string used by the calling workflow.
    //
    // Expected failure cases:
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    private string HashCode(EmailOtpChallenge challenge, string code)
    {
        var payload =
            $"{challenge.Purpose}|{challenge.EmailOtpChallengeId:N}|{code.Trim()}";

        using var hmac = new HMACSHA256(
            Encoding.UTF8.GetBytes(_otpOptions.HashKey.Trim())
        );

        return Convert.ToHexString(
            hmac.ComputeHash(Encoding.UTF8.GetBytes(payload))
        );
    }

    // Purpose:
    // Compares a submitted OTP hash with the stored hash using a timing-resistant comparison.
    //
    // Called by:
    // Other methods inside EmailOtpAuthenticationService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - challenge: The challenge value required by this operation.
    // - code: The one-time verification code or stable application code used by the workflow.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A bool used by the calling workflow.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    private bool CodeMatches(EmailOtpChallenge challenge, string code)
    {
        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (string.IsNullOrWhiteSpace(code) ||
            code.Trim().Length != _otpOptions.CodeLength)
        {
            // Step: Hash the one-time code before persistence so the plaintext verification
            // code is never stored.
            return false;
        }

        // Step: Hash the one-time code before persistence so the plaintext verification code
        // is never stored.
        try
        {
            // Step: Hash the one-time code before persistence so the plaintext verification
            // code is never stored.
            var expected = Convert.FromHexString(
                // Step: Hash the one-time code before persistence so the plaintext
                // verification code is never stored.
                HashCode(challenge, code)
            );

            var actual = Convert.FromHexString(challenge.CodeHash);

            return CryptographicOperations.FixedTimeEquals(expected, actual);
        }
        catch (FormatException)
        {
            return false;
        }
    }

    // Purpose:
    // Trims and lowercases an email address so Identity and uniqueness comparisons use a
    // consistent representation.
    //
    // Called by:
    // Other methods inside EmailOtpAuthenticationService; this helper is not exposed directly
    // to controllers.
    //
    // Inputs:
    // - email: The email address or message value used by the authentication or email
    // workflow.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - A string used by the calling workflow.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    private static string NormalizeEmail(string email)
    {
        return email.Trim().ToLowerInvariant();
    }

    // Type overview:
    // Groups application data or behavior used by the AutoCare service layer.
    private sealed class CodeVerification
    {
        // Indicates whether the operation completed successfully and a usable result value is available.
        public bool Succeeded { get; private init; }

        // Contains the challenge value used or returned by this service-layer type.
        public EmailOtpChallenge? Challenge { get; private init; }

        // Contains the result value used or returned by this service-layer type.
        public EmailOtpAuthenticationResult Result { get; private init; }
            = EmailOtpAuthenticationResult.Failure(
                "The verification code is invalid or expired."
            );

        // Purpose:
        // Creates a successful operation result containing the completed workflow value and a
        // no-failure status.
        //
        // Called by:
        // Other service methods that need to construct a consistent CodeVerification outcome.
        //
        // Inputs:
        // - challenge: The challenge value required by this operation.
        //
        // Process:
        // 1. Returns a successful value, a not-found result, or a stable business failure
        // that the controller can translate without inspecting exceptions.
        //
        // Returns:
        // - A CodeVerification used by the calling workflow.
        //
        // Expected failure cases:
        // - Email delivery or configuration failures may prevent the operation from
        // completing where delivery is required.
        public static CodeVerification Success(EmailOtpChallenge challenge)
        {
            return new CodeVerification
            {
                Succeeded = true,
                Challenge = challenge,
                Result = EmailOtpAuthenticationResult.Success(
                    challenge.EmailOtpChallengeId,
                    challenge.ExpiresAt,
                    "Verification code accepted."
                )
            };
        }

        // Purpose:
        // Creates a failed OTP code-verification result containing the supplied
        // authentication failure code.
        //
        // Called by:
        // Other service methods that need to construct a consistent CodeVerification outcome.
        //
        // Inputs:
        // - message: The message value required by this operation.
        //
        // Process:
        // 1. Returns a successful value, a not-found result, or a stable business failure
        // that the controller can translate without inspecting exceptions.
        //
        // Returns:
        // - A CodeVerification used by the calling workflow.
        //
        // Expected failure cases:
        // - Email delivery or configuration failures may prevent the operation from
        // completing where delivery is required.
        public static CodeVerification Fail(string message)
        {
            return new CodeVerification
            {
                Succeeded = false,
                Result = EmailOtpAuthenticationResult.Failure(message)
            };
        }
    }
}
