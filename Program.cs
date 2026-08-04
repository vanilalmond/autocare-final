using AutoCare.Caching;
using AutoCare.Configuration;
using AutoCare.Data;
using AutoCare.Health;
using AutoCare.Infrastructure;
using AutoCare.Observability;
using AutoCare.Models;
using AutoCare.Services;
using AutoCare.Workers;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Microsoft.Extensions.Logging;
using OpenTelemetry.Metrics;
using OpenTelemetry.Resources;
using OpenTelemetry.Trace;
using System.Diagnostics;
using System.Net;
using System.Text;
using System.Text.Json.Serialization;

var builder = WebApplication.CreateBuilder(args);

Activity.DefaultIdFormat = ActivityIdFormat.W3C;
Activity.ForceDefaultIdFormat = true;

builder.Services.AddOptions<ObservabilityOptions>()
    .Bind(builder.Configuration.GetSection(ObservabilityOptions.SectionName))
    .Validate(
        options => options.HasValidConfiguration(),
        "Observability configuration is invalid. Keep Observability:Enabled false locally, or provide a valid OTLP endpoint when enabling telemetry."
    )
    .ValidateOnStart();

var observabilityOptions = builder.Configuration
    .GetSection(ObservabilityOptions.SectionName)
    .Get<ObservabilityOptions>() ?? new ObservabilityOptions();

builder.Logging.Configure(options =>
{
    options.ActivityTrackingOptions =
        ActivityTrackingOptions.TraceId |
        ActivityTrackingOptions.SpanId |
        ActivityTrackingOptions.ParentId;
});

// Production output is structured JSON so the CloudWatch Agent can collect it
// without application-specific parsing. Development keeps the normal readable
// console logger unless JSON output is explicitly requested.
if (observabilityOptions.UseJsonConsole || !builder.Environment.IsDevelopment())
{
    builder.Logging.ClearProviders();
    builder.Logging.AddJsonConsole(options =>
    {
        options.IncludeScopes = true;
        options.TimestampFormat = "O";
    });
}

// The application emits no telemetry outside the process until this is enabled
// and an ADOT/OpenTelemetry Collector endpoint is configured. This keeps local
// development fully offline while preserving the same production code path.
if (observabilityOptions.Enabled)
{
    var serviceVersion = typeof(Program).Assembly
        .GetName()
        .Version?
        .ToString() ?? "unknown";

    builder.Services
        .AddOpenTelemetry()
        .ConfigureResource(resource => resource.AddService(
            serviceName: observabilityOptions.ServiceName,
            serviceNamespace: observabilityOptions.ServiceNamespace,
            serviceVersion: serviceVersion,
            serviceInstanceId: Environment.MachineName
        ))
        .WithTracing(tracing =>
        {
            tracing
                .SetSampler(new ParentBasedSampler(
                    new TraceIdRatioBasedSampler(observabilityOptions.TraceSampleRatio)
                ))
                .AddAspNetCoreInstrumentation(options =>
                {
                    options.RecordException = true;
                    options.Filter = context =>
                        observabilityOptions.TraceHealthCheckRequests ||
                        !context.Request.Path.StartsWithSegments("/health");
                })
                .AddHttpClientInstrumentation(options =>
                {
                    options.RecordException = true;
                })
                .AddAWSInstrumentation()
                .AddSource(
                    AutoCareTelemetry.ActivitySourceName,
                    "AutoCare.MediaAssets",
                    "AutoCare.Caching",
                    "AutoCare.Notifications.Sns",
                    "AutoCare.Notifications.Sqs"
                );

            tracing.AddOtlpExporter(options =>
            {
                options.Endpoint = new Uri(observabilityOptions.OtlpEndpoint);
            });
        })
        .WithMetrics(metrics =>
        {
            metrics
                .AddAspNetCoreInstrumentation()
                .AddHttpClientInstrumentation()
                .AddMeter(AutoCareTelemetry.MeterName);

            metrics.AddOtlpExporter(options =>
            {
                options.Endpoint = new Uri(observabilityOptions.OtlpEndpoint);
            });
        });
}

var connectionString = builder.Configuration.GetConnectionString(
"DefaultConnection"
) ?? throw new InvalidOperationException(
"Connection string 'DefaultConnection' not found."
);

if (string.IsNullOrWhiteSpace(connectionString))
{
    throw new InvalidOperationException(
        "Connection string 'DefaultConnection' is empty. Configure it through User Secrets or the deployment environment."
    );
}

var jwtKey = builder.Configuration["Jwt:Key"]
?? throw new InvalidOperationException("Jwt:Key is missing.");

if (string.IsNullOrWhiteSpace(jwtKey))
{
    throw new InvalidOperationException(
        "Jwt:Key is empty. Configure it through User Secrets or the deployment environment."
    );
}

var jwtIssuer = builder.Configuration["Jwt:Issuer"]
?? throw new InvalidOperationException("Jwt:Issuer is missing.");

var jwtAudience = builder.Configuration["Jwt:Audience"]
?? throw new InvalidOperationException("Jwt:Audience is missing.");

var allowedHosts = builder.Configuration["AllowedHosts"];
if (builder.Environment.IsProduction() &&
    (string.IsNullOrWhiteSpace(allowedHosts) ||
     string.Equals(allowedHosts.Trim(), "*", StringComparison.Ordinal)))
{
    throw new InvalidOperationException(
        "AllowedHosts must name the production domain or public IP address. Do not use '*' in Production."
    );
}

builder.Services.AddOptions<ReverseProxyOptions>()
    .Bind(builder.Configuration.GetSection(ReverseProxyOptions.SectionName))
    .Validate(
        options => options.HasValidConfiguration(),
        "ReverseProxy is enabled but its trusted proxy addresses are invalid."
    )
    .ValidateOnStart();

var reverseProxyOptions = builder.Configuration
    .GetSection(ReverseProxyOptions.SectionName)
    .Get<ReverseProxyOptions>() ?? new ReverseProxyOptions();

if (reverseProxyOptions.Enabled)
{
    builder.Services.Configure<ForwardedHeadersOptions>(options =>
    {
        options.ForwardedHeaders =
            ForwardedHeaders.XForwardedFor |
            ForwardedHeaders.XForwardedProto;

        options.KnownNetworks.Clear();
        options.KnownProxies.Clear();

        foreach (var trustedProxyAddress in reverseProxyOptions.TrustedProxyAddresses)
        {
            options.KnownProxies.Add(IPAddress.Parse(trustedProxyAddress));
        }
    });
}

builder.Services.AddOptions<CachingOptions>()
    .Bind(builder.Configuration.GetSection(CachingOptions.SectionName))
    .Validate(
        options => options.HasValidConfiguration(),
        "Caching configuration is invalid. Use Memory locally or provide RedisConfiguration only outside source control."
    )
    .ValidateOnStart();

var cachingOptions = builder.Configuration
    .GetSection(CachingOptions.SectionName)
    .Get<CachingOptions>() ?? new CachingOptions();

if (cachingOptions.Enabled && cachingOptions.UsesRedis)
{
    builder.Services.AddStackExchangeRedisCache(options =>
    {
        options.Configuration = cachingOptions.RedisConfiguration;
        options.InstanceName = cachingOptions.InstanceName;
    });
}
else
{
    // Default local mode. No Redis or AWS resource is required to run AutoCare.
    builder.Services.AddDistributedMemoryCache();
}

builder.Services.AddSingleton<ICacheService, DistributedCacheService>();
builder.Services.AddScoped<CacheInvalidationSaveChangesInterceptor>();

builder.Services.AddOptions<SnsNotificationOptions>()
    .Bind(builder.Configuration.GetSection(SnsNotificationOptions.SectionName))
    .Validate(
        options => options.HasValidConfiguration(),
        "SNS is enabled but Sns:Region or Sns:TopicArn is missing."
    )
    .ValidateOnStart();

builder.Services.AddSingleton<
    IAmazonSimpleNotificationServiceClientFactory,
    AmazonSimpleNotificationServiceClientFactory
>();
builder.Services.AddSingleton<
    ICloudNotificationPublisher,
    SnsCloudNotificationPublisher
>();
builder.Services.AddScoped<NotificationPublishSaveChangesInterceptor>();
builder.Services.AddSingleton<
    ICloudNotificationPublishSuppressor,
    CloudNotificationPublishSuppressor
>();

builder.Services.AddOptions<SqsNotificationOptions>()
    .Bind(builder.Configuration.GetSection(SqsNotificationOptions.SectionName))
    .Validate(
        options => options.HasValidConfiguration(),
        "SQS is enabled but its configuration is invalid. Set Sqs:Region and Sqs:QueueUrl outside source control."
    )
    .ValidateOnStart();

builder.Services.AddSingleton<IAmazonSqsClientFactory, AmazonSqsClientFactory>();
builder.Services.AddHostedService<SqsNotificationWorker>();

builder.Services.AddDbContext<ApplicationDbContext>((serviceProvider, options) =>
    options
        .UseNpgsql(connectionString)
        .AddInterceptors(
            serviceProvider.GetRequiredService<
                CacheInvalidationSaveChangesInterceptor
            >(),
            serviceProvider.GetRequiredService<
                NotificationPublishSaveChangesInterceptor
            >()
        )
);

builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddOptions<EmailOtpOptions>()
    .Bind(builder.Configuration.GetSection(EmailOtpOptions.SectionName));

builder.Services.AddOptions<SmtpEmailOptions>()
    .Bind(builder.Configuration.GetSection(SmtpEmailOptions.SectionName));

builder.Services.AddScoped<ITransactionalEmailSender, SmtpEmailSender>();
builder.Services.AddScoped<
    IEmailOtpAuthenticationService,
    EmailOtpAuthenticationService
>();

builder.Services.AddOptions<S3StorageOptions>()
    .Bind(builder.Configuration.GetSection(S3StorageOptions.SectionName))
    .Validate(
        options => !options.Enabled || options.HasValidConfiguration(),
        "S3 is enabled but its configuration is invalid. Set S3:Region and S3:BucketName outside source control."
    )
    .ValidateOnStart();

// The factory uses the AWS SDK default credential provider chain. It does not read
// access keys from appsettings.json. Use an IAM role after deployment.
builder.Services.AddSingleton<IAmazonS3ClientFactory, AmazonS3ClientFactory>();

builder.Services
.AddDefaultIdentity<ApplicationUser>(identityOptions =>
{
    identityOptions.SignIn.RequireConfirmedAccount = false;
    identityOptions.User.RequireUniqueEmail = true;

    identityOptions.Password.RequiredLength = 8;
    identityOptions.Password.RequireDigit = true;
    identityOptions.Password.RequireUppercase = true;
    identityOptions.Password.RequireLowercase = true;
    identityOptions.Password.RequireNonAlphanumeric = true;
})
.AddRoles<IdentityRole>()
.AddEntityFrameworkStores<ApplicationDbContext>();



builder.Services
.AddAuthentication()
.AddJwtBearer(JwtBearerDefaults.AuthenticationScheme, options =>
{
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidateIssuer = true,
        ValidateAudience = true,
        ValidateLifetime = true,
        ValidateIssuerSigningKey = true,


        ValidIssuer = jwtIssuer,
        ValidAudience = jwtAudience,

        IssuerSigningKey = new SymmetricSecurityKey(
                Encoding.UTF8.GetBytes(jwtKey)
            ),

        NameClaimType = System.Security.Claims.ClaimTypes.Name,
        RoleClaimType = System.Security.Claims.ClaimTypes.Role,

        ClockSkew = TimeSpan.Zero
    };
});


builder.Services.AddAuthorization();

builder.Services.ConfigureApplicationCookie(options =>
{
    options.AccessDeniedPath = "/access-denied";
});

builder.Services.AddCors(options =>
{
    options.AddPolicy("ReactFrontend", policy =>
    {
        policy
        .WithOrigins("http://localhost:5173")
        .AllowAnyHeader()
        .AllowAnyMethod();
    });
});

builder.Services.AddScoped<INotificationService, NotificationService>();

builder.Services.AddScoped<IMediaAssetService, MediaAssetService>();

builder.Services.AddScoped<
IMaintenanceReminderProcessor,
MaintenanceReminderProcessor

>();

builder.Services.AddScoped<
IInventoryTransactionService,
InventoryTransactionService

>();

builder.Services.AddScoped<JwtTokenService>();

builder.Services.AddScoped<
ICustomerBookingRescheduleService,
CustomerBookingRescheduleService

>();

builder.Services.AddScoped<
IMechanicWorkService,
MechanicWorkService

>();

builder.Services.AddScoped<
IRepairRecommendationService,
RepairRecommendationService

>();

builder.Services.AddScoped<
IAdminBookingManagementService,
AdminBookingManagementService

>();

builder.Services.AddScoped<
IAdminInventoryManagementService,
AdminInventoryManagementService

>();

builder.Services.AddScoped<
IAdminUserManagementService,
AdminUserManagementService

>();

builder.Services.AddScoped<
IAdminServiceCentreManagementService,
AdminServiceCentreManagementService

>();

builder.Services.AddScoped<IVehicleService, VehicleService>();

builder.Services.AddScoped<
ICustomerBookingService,
CustomerBookingService

>();

builder.Services.AddScoped<
ICustomerInvoicePaymentService,
CustomerInvoicePaymentService

>();

builder.Services.Configure<ApiBehaviorOptions>(options =>
{
    options.InvalidModelStateResponseFactory = context =>
    {
        var errors = context.ModelState
        .Where(entry => entry.Value?.Errors.Count > 0)
        .ToDictionary(
        entry => string.IsNullOrWhiteSpace(entry.Key)
        ? "request"
        : entry.Key,
        entry => entry.Value!.Errors
        .Select(error =>
        string.IsNullOrWhiteSpace(error.ErrorMessage)
        ? "Invalid value."
        : error.ErrorMessage
        )
        .ToArray()
        );


    var response = new AutoCare.Common.Responses.ApiErrorResponse
    {
        Code = "VALIDATION_ERROR",
        Message = "One or more validation errors occurred.",
        TraceId = context.HttpContext.TraceIdentifier,
        Errors = errors
    };

        return new BadRequestObjectResult(response);
    };


});

builder.Services.Configure<DevelopmentSeedOptions>(
builder.Configuration.GetSection(
DevelopmentSeedOptions.SectionName
)
);

builder.Services.AddScoped<DevelopmentDataSeeder>();

builder.Services.AddHealthChecks()
.AddCheck<DatabaseHealthCheck>(
"postgresql",
tags: new[] { "ready" }
);

builder.Services.AddEndpointsApiExplorer();

builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc(
    "v1",
    new OpenApiInfo
    {
        Title = "AutoCare Cloud API",
        Version = "v1",
        Description =
    "AutoCare vehicle service booking and repair tracking API."
    }
    );


var bearerScheme = new OpenApiSecurityScheme
{
    Name = "Authorization",
    Description =
        "Paste only the JWT token. Swagger adds the Bearer prefix automatically.",
    In = ParameterLocation.Header,
    Type = SecuritySchemeType.Http,
    Scheme = "bearer",
    BearerFormat = "JWT",
    Reference = new OpenApiReference
    {
        Type = ReferenceType.SecurityScheme,
        Id = "Bearer"
    }
};

    options.AddSecurityDefinition("Bearer", bearerScheme);

    options.AddSecurityRequirement(
        new OpenApiSecurityRequirement
        {
        {
            bearerScheme,
            Array.Empty<string>()
        }
        }
    );


});

builder.Services
.AddControllersWithViews()
.AddJsonOptions(options =>
{
    options.JsonSerializerOptions.Converters.Add(
    new JsonStringEnumConverter()
    );
});

var app = builder.Build();

if (reverseProxyOptions.Enabled)
{
    app.UseForwardedHeaders();
}

app.UseMiddleware<RequestObservabilityMiddleware>();
app.UseExceptionHandler("/error");
app.UseStatusCodePagesWithReExecute("/status/{0}");

if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();


app.UseSwagger();

    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint(
            "/swagger/v1/swagger.json",
            "AutoCare Cloud API v1"
        );

        options.RoutePrefix = "swagger";
        options.DocumentTitle = "AutoCare Cloud API";
    });


}
else
{
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseStaticFiles();

app.UseRouting();

app.UseCors("ReactFrontend");

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.MapHealthChecks(
"/health",
new HealthCheckOptions
{
    Predicate = _ => true,
    ResponseWriter = HealthCheckResponseWriter.WriteAsync
}
);

app.MapHealthChecks(
"/health/ready",
new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready"),
    ResponseWriter = HealthCheckResponseWriter.WriteAsync
}
);

app.MapControllerRoute(
name: "default",
pattern: "{controller=Home}/{action=Index}/{id?}"
);

app.MapRazorPages();

using (var scope = app.Services.CreateScope())
{
    var roleManager = scope.ServiceProvider
    .GetRequiredService<RoleManager<IdentityRole>>();


await IdentitySeeder.SeedRolesAsync(roleManager);

    if (app.Environment.IsDevelopment())
    {
        var developmentSeeder = scope.ServiceProvider
            .GetRequiredService<DevelopmentDataSeeder>();

        await developmentSeeder.SeedAsync();
    }


}

app.Run();
