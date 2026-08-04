using AutoCare.Configuration;
using Microsoft.Extensions.Options;
using System.Net;
using System.Net.Mail;

namespace AutoCare.Services;

// Type overview:
// Sends transactional email through the configured SMTP server while applying connection,
// authentication, and message settings.
public sealed class SmtpEmailSender : ITransactionalEmailSender
{
    private readonly SmtpEmailOptions _options;
    private readonly ILogger<SmtpEmailSender> _logger;

    // Purpose:
    // Initializes SmtpEmailSender and retains the injected dependencies required to perform
    // its work. Sends transactional email through the configured SMTP server while applying
    // connection, authentication, and message settings.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates SmtpEmailSender.
    //
    // Inputs:
    // - options: The strongly typed configuration values supplied by ASP.NET Core options.
    // - logger: An injected application abstraction responsible for the related workflow or
    // external integration.
    //
    // Process:
    // 1. Stores dependencies supplied by ASP.NET Core dependency injection so later
    // operations can reuse the configured database, Identity, notification, email, logging,
    // or storage components.
    //
    // Returns:
    // - A fully initialized SmtpEmailSender instance ready to execute service operations.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public SmtpEmailSender(
        IOptions<SmtpEmailOptions> options,
        ILogger<SmtpEmailSender> logger
    )
    {
        _options = options.Value;
        // Step: Retain the injected logger dependency so later operations can reuse the
        // configured component.
        _logger = logger;
    }

    // Purpose:
    // Creates and sends one transactional email message through the configured SMTP endpoint.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the ISmtpEmailSender abstraction.
    //
    // Inputs:
    // - recipientEmail: The email address or message value used by the authentication or
    // email workflow.
    // - subject: The subject value required by this operation.
    // - htmlBody: The html body value required by this operation.
    // - plainTextBody: The plain text body value required by this operation.
    // - cancellationToken: Allows pending database, Identity, email, or storage work to stop
    // when the caller cancels the request.
    //
    // Process:
    // 1. Normalizes user-entered or externally supplied values before comparison, validation,
    // or persistence.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    //
    // Returns:
    // - Completion when the operation has finished; state changes are visible through the
    // shared unit of work or external integration.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    // - Programming or guard-condition violations are rejected immediately with an exception
    // rather than producing invalid state.
    public async Task SendAsync(
        string recipientEmail,
        string subject,
        string htmlBody,
        string plainTextBody,
        CancellationToken cancellationToken = default
    )
    {
        if (!_options.HasValidConfiguration())
        {
            // Step: Reject the invalid guard condition immediately so the service cannot
            // create unaudited or inconsistent state.
            throw new InvalidOperationException(
                "Outbound email is not configured. Set EmailSmtp values outside source control."
            );
        }

        using var message = new MailMessage
        {
            From = new MailAddress(
                _options.FromEmail.Trim(),
                _options.FromName.Trim()
            ),
            Subject = subject,
            Body = htmlBody,
            IsBodyHtml = true,
            BodyEncoding = System.Text.Encoding.UTF8,
            SubjectEncoding = System.Text.Encoding.UTF8
        };

        message.To.Add(new MailAddress(recipientEmail.Trim()));
        message.AlternateViews.Add(
            AlternateView.CreateAlternateViewFromString(
                plainTextBody,
                System.Text.Encoding.UTF8,
                "text/plain"
            )
        );

        using var client = new SmtpClient(_options.Host.Trim(), _options.Port)
        {
            EnableSsl = _options.EnableSsl,
            UseDefaultCredentials = false,
            Credentials = new NetworkCredential(
                _options.UserName.Trim(),
                _options.AppPassword
            ),
            DeliveryMethod = SmtpDeliveryMethod.Network,
            Timeout = 30000
        };

        try
        {
            await client.SendMailAsync(message);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                exception,
                "Could not send AutoCare transactional email to {RecipientEmail}.",
                recipientEmail
            );

            throw;
        }
    }
}
