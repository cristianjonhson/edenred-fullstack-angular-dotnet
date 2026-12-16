using System.IdentityModel.Tokens.Jwt;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Hosting;
using Moq;
using SupportTickets.Api;
using SupportTickets.Domain;
using Xunit;

namespace SupportTickets.Tests;

public sealed class AuthenticationTests
{
    private const string SigningKey = "a-development-signing-key-with-at-least-32-chars";

    [Fact]
    public void Development_issuer_creates_a_role_bearing_token()
    {
        var options = new AuthOptions
        {
            Issuer = "issuer.test",
            Audience = "audience.test",
            SigningKey = SigningKey,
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
        var options = new AuthOptions { SigningKey = SigningKey };

        Assert.Throws<KeyNotFoundException>(() => new DevelopmentTokenIssuer(options).Issue("unknown"));
    }

    [Theory]
    [InlineData("Production", true)]
    [InlineData("Staging", true)]
    [InlineData("Development", false)]
    public void Development_endpoint_is_not_available_outside_allowed_environment(string environmentName, bool notFound)
    {
        var options = new AuthOptions
        {
            SigningKey = SigningKey,
            DevelopmentIssuerEnabled = true,
            DevelopmentUsers = new()
            {
                ["agent"] = new DevelopmentUserProfile
                {
                    Subject = "agent",
                    Email = "agent@example.test",
                    DisplayName = "Agent",
                    Role = UserRole.Agent,
                },
            },
        };
        var environment = new Mock<IHostEnvironment>();
        environment.SetupGet(item => item.EnvironmentName).Returns(environmentName);
        var controller = new AuthController(new DevelopmentTokenIssuer(options), options, environment.Object);

        var result = controller.DevelopmentToken(new AuthController.DevelopmentTokenRequest("agent"));

        if (notFound)
            Assert.IsType<NotFoundResult>(result.Result);
        else
            Assert.IsType<OkObjectResult>(result.Result);
    }
}
