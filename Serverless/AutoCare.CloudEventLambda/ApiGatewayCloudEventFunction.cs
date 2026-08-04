using Amazon.Lambda.APIGatewayEvents;
using Amazon.Lambda.Core;
using Amazon.Lambda.Serialization.SystemTextJson;
using Amazon.SimpleNotificationService;
using Amazon.SimpleNotificationService.Model;
using AutoCare.CloudEventLambda.Models;
using AWS.Lambda.Powertools.Tracing;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

[assembly: LambdaSerializer(typeof(DefaultLambdaJsonSerializer))]

namespace AutoCare.CloudEventLambda;

// API Gateway -> Lambda -> SNS.
//
// The SNS topic delivers the event to the subscribed SQS queue.
// The SQS background worker in the main AutoCare application later
// consumes and processes the message.
//
// The Lambda remains isolated from the AutoCare MVC application and database.
// Purpose:
// Defines the api gateway cloud event function component used by the AutoCare serverless event-delivery workflow.
//
// Developer guidance:
// This code runs independently from the main MVC application. Keep its request and message
// contracts compatible with the event producer and consumer, and avoid introducing a direct
// dependency on the AutoCare application database.
public sealed class ApiGatewayCloudEventFunction
{
    private readonly IAmazonSimpleNotificationService _snsClient;

    private static readonly JsonSerializerOptions JsonOptions =
        new(JsonSerializerDefaults.Web)
        {
            PropertyNameCaseInsensitive = true
        };

    // Purpose:
    // Initializes ApiGatewayCloudEventFunction and stores the dependencies required by this component.
    //
    // Called by:
    // The dependency-injection container calls this constructor when it creates the component.
    //
    // Process:
    // The supplied dependencies are retained for use by later operations.
    //
    // Returns:
    // The constructor returns the initialized component instance and performs no workflow response.
    public ApiGatewayCloudEventFunction()
    {
        // Register the SNS SDK client before creating it so that Powertools
        // can generate an AWS X-Ray subsegment for the SNS Publish operation.
        Tracing.Register<IAmazonSimpleNotificationService>();

        // AWS SDK clients are thread-safe and can be reused between Lambda
        // invocations within the same execution environment.
        _snsClient = new AmazonSimpleNotificationServiceClient();
    }

    // Purpose:
    // Receives an API Gateway request, validates it, converts it into an AutoCare cloud notification event, and publishes it to Amazon SNS.
    //
    // Called by:
    // AWS Lambda invokes this function for requests routed through the configured API Gateway endpoint.
    //
    // Inputs:
    // - request: Supplies the request value required by this operation.
    // - context: Supplies the context value required by this operation.
    //
    // Process:
    // It validates the HTTP method, shared event key, environment configuration, JSON body, and supported event values before publishing.
    //
    // Returns:
    // It returns an API Gateway response describing acceptance or the precise validation/configuration failure.
    // Asynchronous work is awaited so database, network, or runtime resources are not blocked.
    [Tracing(SegmentName = "AutoCareCloudEvent")]
    public async Task<APIGatewayHttpApiV2ProxyResponse> FunctionHandler(
        APIGatewayHttpApiV2ProxyRequest request,
        ILambdaContext context
    )
    {
        var httpMethod = request.RequestContext?.Http?.Method ?? "UNKNOWN";

        // Indexed X-Ray annotations. Do not include the event key,
        // recipient user ID, message body or other sensitive values.
        Tracing.AddAnnotation("Workflow", "ApiGatewayLambdaSnsSqs");
        Tracing.AddAnnotation("HttpMethod", httpMethod);

        // Step: Check the required condition before allowing the workflow to continue.
        if (!string.Equals(
                httpMethod,
                "POST",
                StringComparison.OrdinalIgnoreCase))
        {
            Tracing.AddAnnotation("RequestOutcome", "MethodNotAllowed");

            // Step: Return the completed result to the caller using the existing method contract.
            return Response(
                405,
                new
                {
                    code = "METHOD_NOT_ALLOWED",
                    message = "Only POST is supported."
                }
            );
        }

        var expectedEventKey =
            Environment.GetEnvironmentVariable("AUTOCARE_EVENT_KEY");

        var suppliedEventKey =
            GetHeader(request.Headers, "x-autocare-event-key");

        // Step: Check the required condition before allowing the workflow to continue.
        if (string.IsNullOrWhiteSpace(expectedEventKey))
        {
            Tracing.AddAnnotation(
                "RequestOutcome",
                "EventGatewayNotConfigured"
            );

            context.Logger.LogLine(
                "ERROR: AUTOCARE_EVENT_KEY is not configured " +
                "for this Lambda function."
            );

            // Step: Return the completed result to the caller using the existing method contract.
            return Response(
                503,
                new
                {
                    code = "EVENT_GATEWAY_NOT_CONFIGURED",
                    message = "The event gateway is not configured."
                }
            );
        }

        // Step: Check the required condition before allowing the workflow to continue.
        if (!FixedTimeEquals(expectedEventKey, suppliedEventKey))
        {
            Tracing.AddAnnotation("RequestOutcome", "Unauthorized");

            // Step: Return the completed result to the caller using the existing method contract.
            return Response(
                401,
                new
                {
                    code = "UNAUTHORIZED",
                    message = "The event key is invalid."
                }
            );
        }

        var topicArn =
            Environment.GetEnvironmentVariable("AUTOCARE_SNS_TOPIC_ARN");

        // Step: Check the required condition before allowing the workflow to continue.
        if (string.IsNullOrWhiteSpace(topicArn))
        {
            Tracing.AddAnnotation(
                "RequestOutcome",
                "SnsNotConfigured"
            );

            context.Logger.LogLine(
                "ERROR: AUTOCARE_SNS_TOPIC_ARN is not configured " +
                "for this Lambda function."
            );

            // Step: Return the completed result to the caller using the existing method contract.
            return Response(
                503,
                new
                {
                    code = "SNS_NOT_CONFIGURED",
                    message = "SNS is not configured."
                }
            );
        }

        CloudEventTriggerRequest? triggerRequest;

        // Step: Start the protected operation so expected infrastructure or serialization failures can be translated safely.
        try
        {
            triggerRequest =
                JsonSerializer.Deserialize<CloudEventTriggerRequest>(
                    request.Body ?? string.Empty,
                    JsonOptions
                );
        }
        // Step: Handle the expected failure without exposing sensitive implementation details to the caller.
        catch (JsonException exception)
        {
            Tracing.AddAnnotation("RequestOutcome", "InvalidJson");
            Tracing.AddMetadata(
                "JsonExceptionType",
                exception.GetType().Name
            );

            // Step: Return the completed result to the caller using the existing method contract.
            return Response(
                400,
                new
                {
                    code = "INVALID_JSON",
                    message = "Request body must be valid JSON."
                }
            );
        }

        // Step: Check the required condition before allowing the workflow to continue.
        if (!IsValid(triggerRequest, out var validationMessage))
        {
            Tracing.AddAnnotation("RequestOutcome", "InvalidEvent");

            // Step: Return the completed result to the caller using the existing method contract.
            return Response(
                400,
                new
                {
                    code = "INVALID_EVENT",
                    message = validationMessage
                }
            );
        }

        var notificationType =
            triggerRequest!.NotificationType.Trim();

        Tracing.AddAnnotation("RequestValidated", true);
        Tracing.AddAnnotation(
            "NotificationType",
            notificationType
        );
        Tracing.AddAnnotation(
            "HasRelatedEntity",
            triggerRequest.RelatedEntityId.HasValue
        );

        var notificationEvent = new CloudNotificationMessage(
            Guid.NewGuid(),
            DateTimeOffset.UtcNow,
            triggerRequest.RecipientUserId.Trim(),
            notificationType,
            triggerRequest.Title.Trim(),
            triggerRequest.Message.Trim(),
            string.IsNullOrWhiteSpace(
                triggerRequest.RelatedEntityType
            )
                ? null
                : triggerRequest.RelatedEntityType.Trim(),
            triggerRequest.RelatedEntityId
        );
        Tracing.AddAnnotation(
            "EventId",
            notificationEvent.EventId.ToString()
        );

        // Step: Start the protected operation so expected infrastructure or serialization failures can be translated safely.
        try
        {
            var publishResponse =
                await PublishAutoCareEventToSns(
                    topicArn,
                    notificationEvent
                ).ConfigureAwait(false);

            Tracing.AddAnnotation(
                "PublishOutcome",
                "Accepted"
            );

            Tracing.AddAnnotation(
                "RequestOutcome",
                "Accepted"
            );

            // Metadata is visible in the trace but is not indexed.
            Tracing.AddMetadata(
                "SnsMessageId",
                publishResponse.MessageId ?? string.Empty
            );

            context.Logger.LogLine(
                $"Published AutoCare cloud event. " +
                $"EventId: {notificationEvent.EventId}; " +
                $"NotificationType: " +
                $"{notificationEvent.NotificationType}; " +
                $"SnsMessageId: {publishResponse.MessageId}"
            );

            // Step: Return the completed result to the caller using the existing method contract.
            return Response(
                202,
                new
                {
                    eventId = notificationEvent.EventId,
                    status = "Accepted"
                }
            );
        }
        // Step: Handle the expected failure without exposing sensitive implementation details to the caller.
        catch (AmazonSimpleNotificationServiceException exception)
        {
            Tracing.AddAnnotation(
                "PublishOutcome",
                "SnsRejected"
            );

            Tracing.AddAnnotation(
                "RequestOutcome",
                "EventDeliveryUnavailable"
            );

            Tracing.AddMetadata(
                "SnsErrorCode",
                exception.ErrorCode ?? "Unknown"
            );

            Tracing.AddMetadata(
                "SnsStatusCode",
                (int)exception.StatusCode
            );

            context.Logger.LogLine(
                $"ERROR: Amazon SNS rejected the AutoCare cloud event. " +
                $"EventId: {notificationEvent.EventId}; " +
                $"ErrorCode: {exception.ErrorCode}; " +
                $"StatusCode: {(int)exception.StatusCode}; " +
                $"Error: {exception.Message}"
            );

            // Step: Return the completed result to the caller using the existing method contract.
            return Response(
                503,
                new
                {
                    code = "EVENT_DELIVERY_UNAVAILABLE",
                    message = "The event could not be queued."
                }
            );
        }
        // Step: Handle the expected failure without exposing sensitive implementation details to the caller.
        catch (Exception exception)
        {
            Tracing.AddAnnotation(
                "PublishOutcome",
                "Failed"
            );

            Tracing.AddAnnotation(
                "RequestOutcome",
                "EventDeliveryUnavailable"
            );

            Tracing.AddMetadata(
                "PublishExceptionType",
                exception.GetType().FullName ??
                exception.GetType().Name
            );

            context.Logger.LogLine(
                $"ERROR: Unable to publish AutoCare cloud event. " +
                $"EventId: {notificationEvent.EventId}; " +
                $"ErrorType: {exception.GetType().Name}; " +
                $"Error: {exception.Message}"
            );

            // Step: Return the completed result to the caller using the existing method contract.
            return Response(
                503,
                new
                {
                    code = "EVENT_DELIVERY_UNAVAILABLE",
                    message = "The event could not be queued."
                }
            );
        }
    }

    /// <summary>
    /// Publishes the validated AutoCare notification event to Amazon SNS.
    ///
    /// This method receives its own X-Ray subsegment. The registered SNS
    /// client creates a nested AWS SDK subsegment for the Publish call.
    /// </summary>
    // Purpose:
    // Publishes the validated AutoCare notification event to Amazon SNS for asynchronous delivery.
    //
    // Called by:
    // The Lambda request handler calls this method only after authentication, configuration, and payload validation succeed.
    //
    // Inputs:
    // - topicArn: Supplies the topic arn value required by this operation.
    // - notificationEvent: Supplies the notification event value required by this operation.
    //
    // Process:
    // It constructs the SNS request, serializes the event, attaches routing attributes, and awaits the AWS publish operation.
    //
    // Returns:
    // It returns the SNS publish response; AWS SDK failures are handled by the request handler.
    // Asynchronous work is awaited so database, network, or runtime resources are not blocked.
    [Tracing(SegmentName = "PublishAutoCareEventToSns")]
    // Step: Publish the validated event to SNS so downstream processing can continue asynchronously.
    private async Task<PublishResponse> PublishAutoCareEventToSns(
        string topicArn,
        CloudNotificationMessage notificationEvent
    )
    {
        var publishRequest = new PublishRequest
        {
            TopicArn = topicArn,
            Subject = BuildSubject(
                notificationEvent.NotificationType
            ),
            // Step: Serialize the validated value into the JSON format expected by the receiving component.
            Message = JsonSerializer.Serialize(
                notificationEvent,
                JsonOptions
            ),
            MessageAttributes =
                new Dictionary<string, MessageAttributeValue>
                {
                    ["eventType"] =
                        new MessageAttributeValue
                        {
                            DataType = "String",
                            StringValue = "AutoCare.Notification"
                        },

                    ["notificationType"] =
                        new MessageAttributeValue
                        {
                            DataType = "String",
                            StringValue =
                                notificationEvent.NotificationType
                        }
                }
        };

        // Step: Return the completed result to the caller using the existing method contract.
        return await _snsClient
            // Step: Publish the validated event to SNS so downstream processing can continue asynchronously.
            .PublishAsync(publishRequest)
            .ConfigureAwait(false);
    }

    // Purpose:
    // Evaluates whether is valid is true for the supplied values.
    //
    // Called by:
    // The surrounding workflow calls this helper before continuing with a protected or conditional operation.
    //
    // Inputs:
    // - request: Supplies the request value required by this operation.
    // - message: Supplies the message value required by this operation.
    //
    // Process:
    // It performs the relevant comparison without modifying application state.
    //
    // Returns:
    // It returns true when the condition is satisfied; otherwise, it returns false.
    private static bool IsValid(
        CloudEventTriggerRequest? request,
        out string message
    )
    {
        // Step: Check the required condition before allowing the workflow to continue.
        if (request is null)
        {
            message = "Request body is required.";
            // Step: Return the completed result to the caller using the existing method contract.
            return false;
        }

        // Step: Check the required condition before allowing the workflow to continue.
        if (string.IsNullOrWhiteSpace(
                request.RecipientUserId) ||
            request.RecipientUserId.Length > 450)
        {
            message =
                "recipientUserId is required and must be " +
                "at most 450 characters.";

            // Step: Return the completed result to the caller using the existing method contract.
            return false;
        }

        // Step: Check the required condition before allowing the workflow to continue.
        if (!Enum.TryParse<NotificationTypeValue>(
                request.NotificationType,
                ignoreCase: true,
                out _))
        {
            message = "notificationType is not supported.";
            // Step: Return the completed result to the caller using the existing method contract.
            return false;
        }

        // Step: Check the required condition before allowing the workflow to continue.
        if (string.IsNullOrWhiteSpace(request.Title) ||
            request.Title.Trim().Length > 150)
        {
            message =
                "title is required and must be at most " +
                "150 characters.";

            // Step: Return the completed result to the caller using the existing method contract.
            return false;
        }

        // Step: Check the required condition before allowing the workflow to continue.
        if (string.IsNullOrWhiteSpace(request.Message) ||
            request.Message.Trim().Length > 1000)
        {
            message =
                "message is required and must be at most " +
                "1000 characters.";

            // Step: Return the completed result to the caller using the existing method contract.
            return false;
        }

        var hasRelatedEntityType =
            !string.IsNullOrWhiteSpace(
                request.RelatedEntityType
            );

        var hasRelatedEntityId =
            request.RelatedEntityId.HasValue;

        // Step: Check the required condition before allowing the workflow to continue.
        if (hasRelatedEntityType != hasRelatedEntityId)
        {
            message =
                "relatedEntityType and relatedEntityId " +
                "must be supplied together.";

            // Step: Return the completed result to the caller using the existing method contract.
            return false;
        }

        // Step: Check the required condition before allowing the workflow to continue.
        if (hasRelatedEntityType &&
            !Enum.TryParse<RelatedEntityTypeValue>(
                request.RelatedEntityType,
                ignoreCase: true,
                out _))
        {
            message = "relatedEntityType is not supported.";
            // Step: Return the completed result to the caller using the existing method contract.
            return false;
        }

        message = string.Empty;
        // Step: Return the completed result to the caller using the existing method contract.
        return true;
    }

    // Purpose:
    // Creates a consistent API Gateway HTTP response containing JSON and no-cache headers.
    //
    // Called by:
    // The Lambda request handler calls this helper for every success and failure path.
    //
    // Inputs:
    // - statusCode: Supplies the status code value required by this operation.
    // - body: Supplies the body value required by this operation.
    //
    // Process:
    // It serializes the supplied body with the shared JSON settings and assigns the requested HTTP status code.
    //
    // Returns:
    // It returns an APIGatewayHttpApiV2ProxyResponse ready for API Gateway.
    private static APIGatewayHttpApiV2ProxyResponse Response(
        int statusCode,
        object body
    ) => new()
    {
        StatusCode = statusCode,

        Headers = new Dictionary<string, string>
        {
            ["content-type"] = "application/json",
            ["cache-control"] = "no-store"
        },

        // Step: Serialize the validated value into the JSON format expected by the receiving component.
        Body = JsonSerializer.Serialize(body, JsonOptions)
    };

    // Purpose:
    // Retrieves header required by the surrounding workflow.
    //
    // Called by:
    // The owning controller, page, service, or runtime calls this operation when the data is needed.
    //
    // Inputs:
    // - string: Supplies the string value required by this operation.
    // - headers: Supplies the headers value required by this operation.
    // - name: Supplies the name value required by this operation.
    //
    // Process:
    // It reads the supplied identifiers or filters, applies the relevant lookup rules, and prepares the result for the caller.
    //
    // Returns:
    // It returns the requested value or an empty/not-found result according to the method contract.
    private static string? GetHeader(
        IDictionary<string, string>? headers,
        string name
    )
    {
        // Step: Check the required condition before allowing the workflow to continue.
        if (headers is null)
        {
            // Step: Return the completed result to the caller using the existing method contract.
            return null;
        }

        // Step: Return the completed result to the caller using the existing method contract.
        return headers
            .FirstOrDefault(pair =>
                string.Equals(
                    pair.Key,
                    name,
                    StringComparison.OrdinalIgnoreCase
                )
            )
            .Value;
    }

    // Purpose:
    // Evaluates whether fixed time equals is true for the supplied values.
    //
    // Called by:
    // The surrounding workflow calls this helper before continuing with a protected or conditional operation.
    //
    // Inputs:
    // - expected: Supplies the expected value required by this operation.
    // - supplied: Supplies the supplied value required by this operation.
    //
    // Process:
    // It performs the relevant comparison without modifying application state.
    //
    // Returns:
    // It returns true when the condition is satisfied; otherwise, it returns false.
    private static bool FixedTimeEquals(
        string expected,
        string? supplied
    )
    {
        // Step: Check the required condition before allowing the workflow to continue.
        if (string.IsNullOrEmpty(supplied))
        {
            // Step: Return the completed result to the caller using the existing method contract.
            return false;
        }

        var expectedBytes =
            Encoding.UTF8.GetBytes(expected);

        var suppliedBytes =
            Encoding.UTF8.GetBytes(supplied);

        // Step: Return the completed result to the caller using the existing method contract.
        return expectedBytes.Length ==
               suppliedBytes.Length &&
               CryptographicOperations.FixedTimeEquals(
                   expectedBytes,
                   suppliedBytes
               );
    }

    // Purpose:
    // Builds the build subject value in the format required by the caller or external service.
    //
    // Called by:
    // The surrounding workflow calls this helper while preparing a response, message, or display value.
    //
    // Inputs:
    // - notificationType: Supplies the notification type value required by this operation.
    //
    // Process:
    // It applies the required formatting, length, and compatibility rules without changing persistent state.
    //
    // Returns:
    // It returns the formatted value.
    private static string BuildSubject(
        string notificationType
    )
    {
        var subject = $"AutoCare: {notificationType}";

        // Step: Return the completed result to the caller using the existing method contract.
        return subject.Length <= 100
            ? subject
            : subject[..100];
    }

    // These names must remain aligned with
    // AutoCare.Models.Enums.NotificationType.
    // Purpose:
    // Defines the supported notification type value values used by AutoCare.
    //
    // Developer guidance:
    // These values may be persisted, serialized, compared in business rules, or displayed in the UI.
    // Rename or reorder values only after checking database migrations, API contracts, and integrations.
    private enum NotificationTypeValue
    {
        // Represents the booking confirmed state used by this workflow.
        BookingConfirmed,
        // Represents the mechanic assigned state used by this workflow.
        MechanicAssigned,
        // Represents the service started state used by this workflow.
        ServiceStarted,
        // Represents the service completed state used by this workflow.
        ServiceCompleted,
        // Represents the repair recommendation created state used by this workflow.
        RepairRecommendationCreated,
        // Represents the repair recommendation decision state used by this workflow.
        RepairRecommendationDecision,
        // Represents the reschedule request submitted state used by this workflow.
        RescheduleRequestSubmitted,
        // Represents the reschedule request decision state used by this workflow.
        RescheduleRequestDecision,
        // Represents the invoice issued state used by this workflow.
        InvoiceIssued,
        // Represents the invoice paid state used by this workflow.
        InvoicePaid,
        // Represents the feedback reminder state used by this workflow.
        FeedbackReminder,
        // Represents the system state used by this workflow.
        System,
        // Represents the maintenance reminder upcoming state used by this workflow.
        MaintenanceReminderUpcoming,
        // Represents the maintenance reminder overdue state used by this workflow.
        MaintenanceReminderOverdue
    }

    // These names must remain aligned with
    // AutoCare.Models.Enums.RelatedEntityType.
    // Purpose:
    // Defines the supported related entity type value values used by AutoCare.
    //
    // Developer guidance:
    // These values may be persisted, serialized, compared in business rules, or displayed in the UI.
    // Rename or reorder values only after checking database migrations, API contracts, and integrations.
    private enum RelatedEntityTypeValue
    {
        // Represents the booking state used by this workflow.
        Booking,
        // Represents the repair recommendation state used by this workflow.
        RepairRecommendation,
        // Represents the reschedule request state used by this workflow.
        RescheduleRequest,
        // Represents the invoice state used by this workflow.
        Invoice,
        // Represents the feedback state used by this workflow.
        Feedback,
        // Represents the vehicle state used by this workflow.
        Vehicle,
        // Represents the system state used by this workflow.
        System,
        // Represents the maintenance reminder state used by this workflow.
        MaintenanceReminder
    }
}
