using System.Text;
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
        Assert.Contains("\"title\":\"Internal server error\"", body);
        Assert.Contains("\"status\":500", body);
        Assert.Contains("An unexpected error occurred.", body);
        Assert.DoesNotContain("database password should not leak", body);
        Assert.DoesNotContain("InvalidOperationException", body);
    }
}
