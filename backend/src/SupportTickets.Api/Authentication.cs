using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using SupportTickets.Application;
using SupportTickets.Domain;

namespace SupportTickets.Api;

public static class AuthenticationSetup
{
    public const string TicketReaderPolicy = "TicketReader";
    public const string TicketWriterPolicy = "TicketWriter";
    public const string SupervisorPolicy = "Supervisor";

    public static IServiceCollection AddTicketAuthentication(
        this IServiceCollection services,
        IConfiguration configuration,
        IHostEnvironment environment)
    {
        var options = configuration.GetSection("Auth").Get<AuthOptions>() ?? new AuthOptions();
        if (string.IsNullOrWhiteSpace(options.SigningKey))
            throw new InvalidOperationException("Auth:SigningKey must be supplied outside source control.");

        services.AddSingleton(options);
        services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
            .AddJwtBearer(jwt =>
            {
                jwt.MapInboundClaims = false;
                jwt.TokenValidationParameters = new TokenValidationParameters
                {
                    ValidateIssuer = true,
                    ValidIssuer = options.Issuer,
                    ValidateAudience = true,
                    ValidAudience = options.Audience,
                    ValidateIssuerSigningKey = true,
                    IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)),
                    ValidateLifetime = true,
                    ClockSkew = TimeSpan.FromSeconds(30),
                    NameClaimType = JwtRegisteredClaimNames.Sub,
                    RoleClaimType = ClaimTypes.Role,
                };
            });

        services.AddAuthorizationBuilder()
            .AddPolicy(TicketReaderPolicy, policy => policy.RequireRole(nameof(UserRole.Agent), nameof(UserRole.Supervisor)))
            .AddPolicy(TicketWriterPolicy, policy => policy.RequireRole(nameof(UserRole.Agent), nameof(UserRole.Supervisor)))
            .AddPolicy(SupervisorPolicy, policy => policy.RequireRole(nameof(UserRole.Supervisor)));

        services.AddSingleton<DevelopmentTokenIssuer>();

        return services;
    }
}

public sealed class AuthOptions
{
    public string Issuer { get; init; } = "support-tickets-local";
    public string Audience { get; init; } = "support-tickets-api";
    public string SigningKey { get; init; } = "";
    public bool DevelopmentIssuerEnabled { get; init; }
    public Dictionary<string, DevelopmentUserProfile> DevelopmentUsers { get; init; } = new();
}

public sealed class DevelopmentUserProfile
{
    public string Subject { get; init; } = "";
    public string Email { get; init; } = "";
    public string DisplayName { get; init; } = "";
    public UserRole Role { get; init; }
}

public sealed class DevelopmentTokenIssuer(AuthOptions options)
{
    public string Issue(string profileName)
    {
        if (!options.DevelopmentUsers.TryGetValue(profileName, out var profile))
        throw new KeyNotFoundException("El perfil de usuario de desarrollo no existe.");

        var claims = new[]
        {
            new Claim(JwtRegisteredClaimNames.Sub, profile.Subject),
            new Claim(JwtRegisteredClaimNames.Email, profile.Email),
            new Claim(JwtRegisteredClaimNames.Name, profile.DisplayName),
            new Claim(ClaimTypes.Role, profile.Role.ToString()),
        };
        var credentials = new SigningCredentials(
            new SymmetricSecurityKey(Encoding.UTF8.GetBytes(options.SigningKey)),
            SecurityAlgorithms.HmacSha256);
        var token = new JwtSecurityToken(
            options.Issuer,
            options.Audience,
            claims,
            DateTime.UtcNow,
            DateTime.UtcNow.AddHours(1),
            credentials);
        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}

public static class ClaimsPrincipalExtensions
{
    public static AuthenticatedUser ToAuthenticatedUser(this ClaimsPrincipal principal)
    {
        var subject = principal.FindFirstValue(JwtRegisteredClaimNames.Sub)
            ?? throw new InvalidOperationException("Authenticated token has no subject.");
        var role = principal.FindFirstValue(ClaimTypes.Role)
            ?? throw new InvalidOperationException("Authenticated token has no role.");
        if (!Enum.TryParse<UserRole>(role, true, out var parsedRole))
            throw new InvalidOperationException("Authenticated token has an unknown role.");

        return new AuthenticatedUser(
            subject,
            principal.FindFirstValue(JwtRegisteredClaimNames.Email) ?? $"{subject}@local.invalid",
            principal.FindFirstValue(JwtRegisteredClaimNames.Name) ?? subject,
            parsedRole);
    }
}
