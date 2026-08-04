using AutoCare.DTOs.Auth;
using AutoCare.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.IdentityModel.Tokens;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;

namespace AutoCare.Services;

// Type overview:
// Creates signed JWT access tokens containing the authenticated user identity and current
// role claims.
public class JwtTokenService
{
    private readonly IConfiguration _configuration;
    private readonly UserManager<ApplicationUser> _userManager;

    // Purpose:
    // Initializes JwtTokenService and retains the injected dependencies required to perform
    // its work. Creates signed JWT access tokens containing the authenticated user identity
    // and current role claims.
    //
    // Called by:
    // ASP.NET Core dependency injection when it creates JwtTokenService.
    //
    // Inputs:
    // - configuration: The configuration value required by this operation.
    // - userManager: The Identity user whose account or response data is being processed.
    //
    // Process:
    // 1. Stores dependencies supplied by ASP.NET Core dependency injection so later
    // operations can reuse the configured database, Identity, notification, email, logging,
    // or storage components.
    // 2. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    //
    // Returns:
    // - A fully initialized JwtTokenService instance ready to execute service operations.
    //
    // Expected failure cases:
    // - No expected failure is handled locally; unexpected infrastructure failures propagate
    // through the application error-handling pipeline.
    public JwtTokenService(
        IConfiguration configuration,
        UserManager<ApplicationUser> userManager
    )
    {
        // Step: Retain the injected configuration dependency so later operations can reuse
        // the configured component.
        _configuration = configuration;
        // Step: Retain the injected user manager dependency so later operations can reuse the
        // configured component.
        _userManager = userManager;
    }

    // Purpose:
    // Loads the user roles and creates a signed JWT containing identity, email, name, and
    // role claims with the configured lifetime.
    //
    // Called by:
    // API/MVC controllers, background processing, or collaborating services, generally
    // through the IJwtTokenService abstraction.
    //
    // Inputs:
    // - user: The Identity user whose account or response data is being processed.
    //
    // Process:
    // 1. Uses ASP.NET Core Identity to locate accounts, validate credentials or passwords,
    // manage roles, and apply account changes.
    // 2. Evaluates validation, ownership, availability, uniqueness, and allowed-state rules
    // before changing application data.
    // 3. Returns a successful value, a not-found result, or a stable business failure that
    // the controller can translate without inspecting exceptions.
    //
    // Returns:
    // - An asynchronous AuthResponse value used by the calling controller, background task,
    // or service.
    //
    // Expected failure cases:
    // - Submitted values are missing, malformed, outside allowed ranges, or incompatible with
    // the current workflow.
    // - Email delivery or configuration failures may prevent the operation from completing
    // where delivery is required.
    // - Programming or guard-condition violations are rejected immediately with an exception
    // rather than producing invalid state.
    public async Task<AuthResponse> CreateTokenAsync(ApplicationUser user)
    {
        var jwtKey = _configuration["Jwt:Key"]
            ?? throw new InvalidOperationException("Jwt:Key is missing.");

        var jwtIssuer = _configuration["Jwt:Issuer"]
            ?? throw new InvalidOperationException("Jwt:Issuer is missing.");

        var jwtAudience = _configuration["Jwt:Audience"]
            ?? throw new InvalidOperationException("Jwt:Audience is missing.");

        var roles = await _userManager.GetRolesAsync(user);

        var claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, user.Id),
            new Claim(ClaimTypes.NameIdentifier, user.Id),
            new Claim(ClaimTypes.Name, user.FullName),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        // Step: Validate whether the optional or required text contains a usable value before
        // continuing.
        if (!string.IsNullOrWhiteSpace(user.Email))
        {
            claims.Add(new Claim(ClaimTypes.Email, user.Email));
        }

        foreach (var role in roles)
        {
            claims.Add(new Claim(ClaimTypes.Role, role));
        }

        var expiresAt = DateTimeOffset.UtcNow.AddHours(8);

        var securityKey = new SymmetricSecurityKey(
            Encoding.UTF8.GetBytes(jwtKey)
        );

        var credentials = new SigningCredentials(
            securityKey,
            SecurityAlgorithms.HmacSha256
        );

        var token = new JwtSecurityToken(
            issuer: jwtIssuer,
            audience: jwtAudience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAt.UtcDateTime,
            signingCredentials: credentials
        );

        // Step: Map the approved fields into the result contract returned to the caller.
        return new AuthResponse
        {
            AccessToken = new JwtSecurityTokenHandler()
                .WriteToken(token),

            ExpiresAt = expiresAt,
            UserId = user.Id,
            FullName = user.FullName,
            Email = user.Email ?? string.Empty,
            Roles = roles
        };
    }
}