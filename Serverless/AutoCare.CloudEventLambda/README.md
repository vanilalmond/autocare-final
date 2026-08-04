# AutoCare Cloud Event Lambda

## Responsibility

This isolated .NET 8 function implements the small serverless component required by DDAC Task 2:

```text
API Gateway (POST /events/notification)
  -> AutoCare Cloud Event Lambda
  -> Amazon SNS topic
  -> Amazon SQS subscription
  -> AutoCare SQS Notification Worker
  -> In-app notification, when the event did not originate in AutoCare already
```

The main MVC application continues to own bookings, payments, users, and data validation. Lambda does not connect directly to PostgreSQL.

## Build locally

From the AutoCare solution root, build both projects together:

```powershell
dotnet restore AutoCare.sln
dotnet build AutoCare.sln
```

Or build only this Lambda project:

```powershell
cd Serverless\AutoCare.CloudEventLambda
dotnet restore
dotnet build
```

No AWS resource, secret, or deployment is needed to build. Runtime invocation must wait until the cloud setup stage.

## API Gateway contract

- Route: `POST /events/notification`
- Required header: `x-autocare-event-key`
- Header value: must match Lambda environment variable `AUTOCARE_EVENT_KEY`
- Lambda environment variable: `AUTOCARE_SNS_TOPIC_ARN`

Example payload:

```json
{
  "recipientUserId": "IDENTITY_USER_ID",
  "notificationType": "MaintenanceReminderUpcoming",
  "title": "Service reminder",
  "message": "Your vehicle service is due soon.",
  "relatedEntityType": "Vehicle",
  "relatedEntityId": "00000000-0000-0000-0000-000000000000"
}
```

Use an API Gateway authorizer and a private/controlled route in the deployment stage. The event-key check is a second layer and must be stored only as an encrypted Lambda environment value or another managed secret.

## Lambda IAM role later

Grant only:

```json
{
  "Effect": "Allow",
  "Action": "sns:Publish",
  "Resource": "REPLACE_WITH_AUTOCARE_SNS_TOPIC_ARN"
}
```

CloudWatch Logs permissions are normally supplied by the AWS-managed `AWSLambdaBasicExecutionRole` policy.

## Developer onboarding notes

### Runtime flow

1. API Gateway invokes `ApiGatewayCloudEventFunction.FunctionHandler`.
2. The handler accepts only `POST` and verifies `x-autocare-event-key` using a fixed-time comparison.
3. Environment variables provide the expected event key and SNS topic ARN.
4. The JSON body is deserialized into `CloudEventTriggerRequest`.
5. `IsValid` checks required lengths and supported notification/entity values.
6. A schema-compatible `CloudNotificationMessage` is created.
7. `PublishAutoCareEventToSns` serializes and publishes the event with SNS message attributes.
8. The subscribed SQS queue delivers the message to the AutoCare background worker.

### Files a new developer should understand first

- `ApiGatewayCloudEventFunction.cs`: request authentication, validation, tracing, SNS publication, and HTTP responses.
- `Models/CloudEventTriggerRequest.cs`: public API Gateway request contract.
- `Models/CloudNotificationMessage.cs`: SNS/SQS message contract consumed by AutoCare.
- `AutoCare.CloudEventLambda.csproj`: .NET runtime and AWS package dependencies.
- `aws-lambda-tools-defaults.json`: deployment defaults used by AWS Lambda tooling.
- `Properties/launchSettings.json`: local launch profile; it is not a production configuration source.

### Configuration files

JSON does not support comments. Therefore, `aws-lambda-tools-defaults.json` and
`Properties/launchSettings.json` are intentionally kept valid and unchanged.
Use this README and the deployment documentation to explain their keys rather
than adding non-standard JSON comments that could break AWS or .NET tooling.

### Change-safety checklist

- Keep event field names compatible with the producer and SQS consumer.
- Keep notification and related-entity enum names aligned with the main application.
- Do not log the event key, recipient ID, title, or message body.
- Preserve the fixed-time secret comparison.
- Keep the IAM role limited to the required SNS topic and CloudWatch logging.
- Validate deployment environment variables before testing the route.

