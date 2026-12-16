using System.Text.Json;
using SupportTickets.Application;
using SupportTickets.Domain;

namespace SupportTickets.Api;

public sealed class ExceptionMiddleware(RequestDelegate next, ILogger<ExceptionMiddleware> logger)
{
    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception exception)
        {
            var (status, title) = exception switch
            {
                NotFoundException => (404, "Resource not found"),
                InvalidStatusTransitionException => (409, "Conflict"),
                _ => (500, "Internal server error")
            };

            if (status == 500)
                logger.LogError(exception, "Unhandled request error");

            context.Response.StatusCode = status;
            context.Response.ContentType = "application/problem+json";
            await context.Response.WriteAsync(JsonSerializer.Serialize(new
            {
                type = $"https://httpstatuses.com/{status}",
                title,
                status,
                detail = status == 500 ? "An unexpected error occurred." : exception.Message,
                traceId = context.TraceIdentifier
            }));
        }
    }
}
