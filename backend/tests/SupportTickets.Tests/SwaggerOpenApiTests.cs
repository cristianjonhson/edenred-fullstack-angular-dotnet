using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.Hosting;
using Xunit;

namespace SupportTickets.Tests;

public sealed class SwaggerOpenApiTests
{
    [Fact]
    public async Task Swagger_declares_bearer_only_for_authorized_operations()
    {
        var database = Path.Combine(Path.GetTempPath(), $"support-tickets-swagger-{Guid.NewGuid():N}.db");
        try
        {
            await using var factory = new SwaggerApiFactory(database);
            using var client = factory.CreateClient();
            using var document = JsonDocument.Parse(await client.GetStringAsync("/swagger/v1/swagger.json"));
            var root = document.RootElement;

            var bearer = root.GetProperty("components")
                .GetProperty("securitySchemes")
                .GetProperty("Bearer");
            Assert.Equal("http", bearer.GetProperty("type").GetString());
            Assert.Equal("bearer", bearer.GetProperty("scheme").GetString());
            Assert.Equal("JWT", bearer.GetProperty("bearerFormat").GetString());

            var ticketList = root.GetProperty("paths")
                .GetProperty("/api/tickets")
                .GetProperty("get");
            AssertBearerAndResponses(ticketList);

            var developmentToken = root.GetProperty("paths")
                .GetProperty("/api/auth/development-token")
                .GetProperty("post");
            Assert.False(developmentToken.TryGetProperty("security", out _));
        }
        finally
        {
            File.Delete(database);
        }
    }

    private static void AssertBearerAndResponses(JsonElement operation)
    {
        var security = operation.GetProperty("security");
        Assert.Contains(security.EnumerateArray(), requirement => requirement.TryGetProperty("Bearer", out _));

        var responses = operation.GetProperty("responses");
        Assert.True(responses.TryGetProperty("401", out var unauthorized));
        Assert.True(responses.TryGetProperty("403", out var forbidden));
        Assert.False(unauthorized.TryGetProperty("content", out _));
        Assert.False(forbidden.TryGetProperty("content", out _));
    }

    private sealed class SwaggerApiFactory(string database) : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Test");
            builder.UseSetting("Auth:SigningKey", "swagger-test-signing-key-with-32-chars");
            builder.UseSetting("Auth:DevelopmentIssuerEnabled", "true");
            builder.UseSetting("Database:Provider", "Sqlite");
            builder.UseSetting("Database:InitializeSchema", "true");
            builder.UseSetting("Database:InitializeData", "true");
            builder.UseSetting("ConnectionStrings:Tickets", $"Data Source={database}");
            builder.UseSetting("Cors:Origins:0", "http://localhost:4200");
        }
    }
}
