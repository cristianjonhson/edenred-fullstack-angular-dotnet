using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.OpenApi.Models;
using Swashbuckle.AspNetCore.SwaggerGen;

namespace SupportTickets.Api;

public sealed class SwaggerAuthorizationOperationFilter : IOperationFilter
{
    public void Apply(OpenApiOperation operation, OperationFilterContext context)
    {
        var methodAttributes = context.MethodInfo.GetCustomAttributes(inherit: true);
        var controllerAttributes = context.MethodInfo.DeclaringType?.GetCustomAttributes(inherit: true)
            ?? Array.Empty<object>();
        var attributes = methodAttributes.Concat(controllerAttributes).ToArray();

        if (attributes.OfType<AllowAnonymousAttribute>().Any() || !attributes.OfType<AuthorizeAttribute>().Any())
            return;

        var bearerReference = new OpenApiSecurityScheme
        {
            Reference = new OpenApiReference
            {
                Type = ReferenceType.SecurityScheme,
                Id = "Bearer",
            },
        };

        operation.Security ??= new List<OpenApiSecurityRequirement>();
        operation.Security.Add(new OpenApiSecurityRequirement
        {
            [bearerReference] = Array.Empty<string>(),
        });

        operation.Responses.TryAdd("401", new OpenApiResponse
        {
            Description = "Authentication is required or the bearer token is invalid.",
        });
        operation.Responses.TryAdd("403", new OpenApiResponse
        {
            Description = "The authenticated user does not have the required role.",
        });
    }
}
