> **Maintainer note:** This file documents an operational or deployment workflow. Validate environment-specific names, regions, resources, and permissions before applying commands.

# AutoCare Deployment Readiness

## What this hardening patch changes

- Production seeding is disabled by default. `appsettings.Development.json` keeps it enabled for local development.
- The main solution now builds both the MVC/API application and the separate Lambda project.
- AWS configuration templates remain disabled and contain no credentials.
- `appsettings.S3.json` is replaced by `appsettings.S3.example.json`; actual S3 settings must come from User Secrets or `/etc/autocare/autocare.env`.
- The deployment environment template starts with memory cache. Change to Redis only after ElastiCache exists and is reachable.
- Reverse-proxy forwarded headers are enabled only when explicit trusted proxy addresses are configured.
- Customer uploads cannot create mechanic-only repair or completion evidence. Mechanic evidence is limited to assigned, eligible booking states.

## Required local verification

From the directory containing `AutoCare.sln`:

```powershell
dotnet restore AutoCare.sln
dotnet build AutoCare.sln
dotnet run --project AutoCare.csproj
```

Then verify:

```text
http://localhost:5233/health
http://localhost:5233/health/ready
http://localhost:5233/swagger
```

The console should confirm the SQS worker is disabled while `Sqs:Enabled=false`.

## Before a real deployment

1. Set a non-wildcard `AllowedHosts` value in `/etc/autocare/autocare.env`.
2. Keep `DevelopmentSeed__Enabled=false`.
3. Use the supplied systemd and Nginx templates. Bind the app to `127.0.0.1:8080`; do not expose that port in the EC2 security group.
4. Keep cache provider as `Memory` until an ElastiCache endpoint is configured.
5. Enable S3, SNS, SQS, and observability one at a time only after each AWS resource and IAM role exists.
6. Deploy TLS before any real authenticated usage.
7. Build and package the Lambda project independently or through `AutoCare.sln` before deploying it through the AWS Lambda tools.

## Local repository cleanup

After confirming the patch works, run the cleanup script in this package. It removes generated `bin`, `obj`, `.vs`, Visual Studio user settings, and timestamped backup files. It does not touch application source or database files.
