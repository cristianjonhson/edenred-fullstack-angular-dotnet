using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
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
            var create = await client.PostAsJsonAsync("/api/tickets", new
            {
                title = "Authenticated ticket",
                description = "This ticket proves the authenticated author flow.",
                priority = "High",
            });
            Assert.Equal(HttpStatusCode.OK, create.StatusCode);
            var created = await create.Content.ReadFromJsonAsync<TicketPayload>();

            var forbidden = await client.PatchAsJsonAsync($"/api/tickets/{created!.Id}/status", new { status = "InProgress" });
            Assert.Equal(HttpStatusCode.Forbidden, forbidden.StatusCode);

            client.DefaultRequestHeaders.Authorization = Bearer(factory.Issue("supervisor", UserRole.Supervisor));
            var allowed = await client.PatchAsJsonAsync($"/api/tickets/{created.Id}/status", new { status = "InProgress" });
            Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
        }
        finally
        {
            File.Delete(database);
        }
    }

    private static AuthenticationHeaderValue Bearer(string token) => new("Bearer", token);

    private sealed record TicketPayload(Guid Id);

    private sealed class ApiFactory(string database) : WebApplicationFactory<Program>
    {
        private const string SigningKey = "integration-only-signing-key-with-32-chars";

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
    }
}
