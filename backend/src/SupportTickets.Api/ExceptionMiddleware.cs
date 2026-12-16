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
                NotFoundException => (404, "Recurso no encontrado"),
                InvalidStatusTransitionException => (409, "Conflicto"),
                _ => (500, "Error interno del servidor")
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
                detail = status == 500 ? "Ocurrió un error inesperado." : exception.Message,
                traceId = context.TraceIdentifier
            }));
        }
    }
}
