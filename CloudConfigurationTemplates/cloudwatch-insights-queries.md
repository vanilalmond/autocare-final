> **Maintainer note:** This file documents an operational or deployment workflow. Validate environment-specific names, regions, resources, and permissions before applying commands.

# CloudWatch Logs Insights Queries

## Failed requests
```text
fields @timestamp, TraceId, HttpMethod, RequestPath, StatusCode, ElapsedMilliseconds
| filter StatusCode >= 500
| sort @timestamp desc
| limit 50
```

## Slow requests
```text
fields @timestamp, TraceId, HttpMethod, RequestPath, StatusCode, ElapsedMilliseconds
| filter ElapsedMilliseconds >= 1000
| sort ElapsedMilliseconds desc
| limit 50
```

## Cache activity
```text
fields @timestamp, @message
| filter @message like /Cache hit|Cache miss|Cache invalidated/
| sort @timestamp desc
| limit 100
```

## S3, SNS, or SQS failures
```text
fields @timestamp, @message, TraceId
| filter @message like /S3|SNS|SQS/
| filter @message like /failed|error|rejected/
| sort @timestamp desc
| limit 100
```
