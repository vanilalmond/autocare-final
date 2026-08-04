namespace AutoCare.Services;

// Type overview:
// Defines the abstraction used to send transactional email messages.
// Implementations should keep HTTP concerns in controllers and return stable domain results for
// expected business-rule failures.
public interface ITransactionalEmailSender
{
    // Purpose:
    // Creates and sends one transactional email message through the configured SMTP endpoint.
    //
    // Called by:
    // Controllers, background processors, or other services through the
    // ITransactionalEmailSender contract; normally implemented by TransactionalEmailSender.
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
    // 1. Defines the asynchronous service contract that a concrete implementation must fulfil
    // without prescribing its internal implementation.
    //
    // Returns:
    // - Completion when the operation has finished; state changes are visible through the
    // shared unit of work or external integration.
    //
    // Expected failure cases:
    // - Concrete implementations may return documented business failures or propagate
    // unexpected infrastructure exceptions according to the contract.
    Task SendAsync(
        string recipientEmail,
        string subject,
        string htmlBody,
        string plainTextBody,
        CancellationToken cancellationToken = default
    );
}
