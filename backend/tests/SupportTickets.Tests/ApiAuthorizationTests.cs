using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.IdentityModel.Tokens;
using SupportTickets.Api;
using SupportTickets.Domain;
using Xunit;

namespace SupportTickets.Tests;

public sealed class ApiAuthorizationTests
{
    [Fact]
    public async Task Api_requires_a_valid_token_and_enforces_supervisor_policy()
    {
        var database = Path.Combine(Path.GetTempPath(), $"support-tickets-auth-{Guid.NewGuid():N}.db");
        try
        {
            await using var factory = new ApiFactory(database);
            using var client = factory.CreateClient();

            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/tickets?page=1&pageSize=1")).StatusCode);

            client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", "not-a-token");
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/tickets?page=1&pageSize=1")).StatusCode);

            client.DefaultRequestHeaders.Authorization = Bearer(factory.Issue("agent", UserRole.Agent));
            client.DefaultRequestHeaders.Add("X-User", "attacker@example.test");
            var invalid = await client.PostAsJsonAsync("/api/tickets", new
            {
                title = "    ",
                description = "This description is valid, but the title is whitespace.",
                priority = "High",
            });
            Assert.Equal(HttpStatusCode.BadRequest, invalid.StatusCode);
            Assert.Equal("application/problem+json", invalid.Content.Headers.ContentType?.MediaType);
            using (var invalidJson = JsonDocument.Parse(await invalid.Content.ReadAsStringAsync()))
            {
                Assert.Equal(400, invalidJson.RootElement.GetProperty("status").GetInt32());
                Assert.Equal("Solicitud inválida", invalidJson.RootElement.GetProperty("title").GetString());
                Assert.True(invalidJson.RootElement.TryGetProperty("errors", out _));
                Assert.True(invalidJson.RootElement.TryGetProperty("traceId", out _));
            }

            var create = await client.PostAsJsonAsync("/api/tickets", new
            {
                title = "Authenticated ticket",
                description = "This ticket proves the authenticated author flow.",
                priority = "High",
            });
            Assert.Equal(HttpStatusCode.OK, create.StatusCode);
            var created = await create.Content.ReadFromJsonAsync<TicketPayload>();
            Assert.Equal("agent", created!.CreatedBy);
            Assert.NotEqual(Guid.Empty, created.CreatedByUserId);

            var comment = await client.PostAsJsonAsync($"/api/tickets/{created.Id}/comments", new { text = "Authenticated comment" });
            Assert.Equal(HttpStatusCode.OK, comment.StatusCode);
            var createdComment = await comment.Content.ReadFromJsonAsync<CommentPayload>();
            Assert.Equal("agent", createdComment!.CreatedBy);
            Assert.Equal(created.CreatedByUserId, createdComment.CreatedByUserId);

            var updatePayload = new
            {
                title = "Updated authenticated ticket",
                description = "The supervisor-only update must reject this agent.",
                priority = "Critical",
            };
            var forbiddenUpdate = await client.PutAsJsonAsync($"/api/tickets/{created.Id}", updatePayload);
            Assert.Equal(HttpStatusCode.Forbidden, forbiddenUpdate.StatusCode);

            var forbidden = await client.PatchAsJsonAsync($"/api/tickets/{created!.Id}/status", new { status = "InProgress" });
            Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

            client.DefaultRequestHeaders.Authorization = Bearer(factory.Issue("supervisor", UserRole.Supervisor));
            var allowedUpdate = await client.PutAsJsonAsync($"/api/tickets/{created.Id}", updatePayload);
            Assert.Equal(HttpStatusCode.OK, allowedUpdate.StatusCode);
            var allowed = await client.PatchAsJsonAsync($"/api/tickets/{created.Id}/status", new { status = "InProgress" });
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }
        finally
        {
            File.Delete(database);
        }
    }

    [Fact]
    public async Task Api_rejects_expired_and_mismatched_jwt_metadata()
    {
        var database = Path.Combine(Path.GetTempPath(), $"support-tickets-jwt-{Guid.NewGuid():N}.db");
        try
        {
            await using var factory = new ApiFactory(database);
            using var client = factory.CreateClient();

            var expired = factory.IssueCustom(DateTime.UtcNow.AddMinutes(-2), DateTime.UtcNow.AddMinutes(-1), "support-tickets-test", "support-tickets-api-test", ApiFactory.SigningKey);
            client.DefaultRequestHeaders.Authorization = Bearer(expired);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/tickets?page=1&pageSize=1")).StatusCode);

            var wrongAudience = factory.IssueCustom(DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(10), "support-tickets-test", "wrong-audience", ApiFactory.SigningKey);
            client.DefaultRequestHeaders.Authorization = Bearer(wrongAudience);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/tickets?page=1&pageSize=1")).StatusCode);

            var wrongSignature = factory.IssueCustom(DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(10), "support-tickets-test", "support-tickets-api-test", "wrong-signing-key-with-32-characters");
            client.DefaultRequestHeaders.Authorization = Bearer(wrongSignature);
            Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/api/tickets?page=1&pageSize=1")).StatusCode);
        }
        finally
        {
            File.Delete(database);
        }
    }

    private static AuthenticationHeaderValue Bearer(string token) => new("Bearer", token);

    private sealed record TicketPayload(Guid Id, string CreatedBy, Guid? CreatedByUserId);
    private sealed record CommentPayload(Guid Id, string CreatedBy, Guid? CreatedByUserId);

    private sealed class ApiFactory(string database) : WebApplicationFactory<Program>
    {
        public const string SigningKey = "integration-only-signing-key-with-32-chars";

        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
        {
            builder.UseEnvironment("Test");
            builder.UseSetting("Auth:SigningKey", SigningKey);
            builder.UseSetting("Auth:Issuer", "support-tickets-test");
            builder.UseSetting("Auth:Audience", "support-tickets-api-test");
            builder.UseSetting("Database:Provider", "Sqlite");
            builder.UseSetting("Database:InitializeSchema", "true");
            builder.UseSetting("ConnectionStrings:Tickets", $"Data Source={database}");
            builder.UseSetting("Cors:Origins:0", "http://localhost:4200");
        }

        public string Issue(string subject, UserRole role)
            => new DevelopmentTokenIssuer(new AuthOptions
            {
                Issuer = "support-tickets-test",
                Audience = "support-tickets-api-test",
                SigningKey = SigningKey,
                DevelopmentUsers = new()
                {
                    [subject] = new DevelopmentUserProfile
                    {
                        Subject = subject,
                        Email = $"{subject}@example.test",
                        DisplayName = subject,
                        Role = role,
                    },
                },
            }).Issue(subject);

        public string IssueCustom(DateTime notBefore, DateTime expires, string issuer, string audience, string signingKey)
        {
            var token = new JwtSecurityToken(
                issuer,
                audience,
                new[]
                {
                    new Claim(JwtRegisteredClaimNames.Sub, "agent"),
                    new Claim(ClaimTypes.Role, UserRole.Agent.ToString()),
                },
                notBefore,
                expires,
                new SigningCredentials(
                    new SymmetricSecurityKey(Encoding.UTF8.GetBytes(signingKey)),
                    SecurityAlgorithms.HmacSha256));
            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}
