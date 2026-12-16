using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging.Abstractions;
using SupportTickets.Api;
using Xunit;

namespace SupportTickets.Tests;

public sealed class ExceptionMiddlewareTests
{
    [Fact]
    public async Task Unexpected_exception_returns_safe_problem_details()
    {
        var context = new DefaultHttpContext
        {
            Response = { Body = new MemoryStream() }
        };
        RequestDelegate next = _ => throw new InvalidOperationException("database password should not leak");
        var middleware = new ExceptionMiddleware(next, NullLogger<ExceptionMiddleware>.Instance);

        await middleware.InvokeAsync(context);

        context.Response.Body.Position = 0;
        var body = await new StreamReader(context.Response.Body, Encoding.UTF8).ReadToEndAsync();

        Assert.Equal(StatusCodes.Status500InternalServerError, context.Response.StatusCode);
        Assert.Equal("application/problem+json", context.Response.ContentType);
        using var json = JsonDocument.Parse(body);
        Assert.Equal("Error interno del servidor", json.RootElement.GetProperty("title").GetString());
        Assert.Equal(500, json.RootElement.GetProperty("status").GetInt32());
        Assert.Equal("Ocurrió un error inesperado.", json.RootElement.GetProperty("detail").GetString());
        Assert.DoesNotContain("database password should not leak", body);
        Assert.DoesNotContain("InvalidOperationException", body);
    }
}
