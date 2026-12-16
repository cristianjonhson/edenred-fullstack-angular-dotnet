using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.OpenApi.Any;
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
            Description = "Se requiere autenticación o el token Bearer no es válido.",
            Content = ProblemContent(context, 401, "La autenticación falló."),
        });
        operation.Responses.TryAdd("403", new OpenApiResponse
        {
            Description = "El usuario autenticado no tiene el rol requerido.",
            Content = ProblemContent(context, 403, "El usuario autenticado no tiene permiso para realizar esta operación."),
        });
        operation.Responses.TryAdd("500", new OpenApiResponse
        {
            Description = "Ocurrió un error inesperado en el servidor.",
            Content = ProblemContent(context, 500, "Ocurrió un error inesperado."),
        });
    }

    private static Dictionary<string, OpenApiMediaType> ProblemContent(
        OperationFilterContext context,
        int status,
        string exampleDetail)
        => new()
        {
            ["application/problem+json"] = new OpenApiMediaType
            {
                Schema = context.SchemaGenerator.GenerateSchema(typeof(ProblemDetails), context.SchemaRepository),
                Example = new OpenApiObject
                {
                    ["type"] = new OpenApiString($"https://httpstatuses.com/{status}"),
                    ["title"] = new OpenApiString("Problema"),
                    ["status"] = new OpenApiInteger(status),
                    ["detail"] = new OpenApiString(exampleDetail),
                    ["traceId"] = new OpenApiString("00-example-trace-id"),
                },
            },
        };
}
