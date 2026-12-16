using System.IdentityModel.Tokens.Jwt;
using SupportTickets.Api;
using SupportTickets.Domain;
using Xunit;

namespace SupportTickets.Tests;

public sealed class AuthenticationTests
{
    [Fact]
    public void Development_issuer_creates_a_role_bearing_token()
    {
        var options = new AuthOptions
        {
            Issuer = "issuer.test",
            Audience = "audience.test",
            SigningKey = "a-development-signing-key-with-at-least-32-chars",
            DevelopmentUsers = new()
            {
                ["supervisor"] = new DevelopmentUserProfile
                {
                    Subject = "subject-1",
                    Email = "supervisor@example.test",
                    DisplayName = "Supervisor",
                    Role = UserRole.Supervisor,
                },
            },
        };

        var token = new DevelopmentTokenIssuer(options).Issue("supervisor");
        var parsed = new JwtSecurityTokenHandler().ReadJwtToken(token);

        Assert.Equal("subject-1", parsed.Subject);
        Assert.Contains(parsed.Claims, claim => claim.Type == System.Security.Claims.ClaimTypes.Role && claim.Value == "Supervisor");
        Assert.Equal("issuer.test", parsed.Issuer);
        Assert.Equal("audience.test", parsed.Audiences.Single());
    }

    [Fact]
    public void Development_issuer_rejects_unknown_profiles()
    {
        var options = new AuthOptions { SigningKey = "a-development-signing-key-with-at-least-32-chars" };

        Assert.Throws<KeyNotFoundException>(() => new DevelopmentTokenIssuer(options).Issue("unknown"));
    }
}
