using System.Text.Json.Serialization;
using System.Reflection;

using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Mvc;
using SupportTickets.Api;
using SupportTickets.Application;
using SupportTickets.Infrastructure;

var builder = WebApplication.CreateBuilder(args);
builder.Services.AddControllers()
    .AddJsonOptions(options =>
        options.JsonSerializerOptions.Converters.Add(new JsonStringEnumConverter()))
    .ConfigureApiBehaviorOptions(options =>
    {
        options.InvalidModelStateResponseFactory = context =>
        {
            var problem = new ValidationProblemDetails(context.ModelState)
            {
                Type = "https://httpstatuses.com/400",
                Title = "Solicitud inválida",
                Status = StatusCodes.Status400BadRequest,
                Detail = "Se produjeron uno o más errores de validación.",
                Instance = context.HttpContext.Request.Path,
            };
            problem.Extensions["traceId"] = context.HttpContext.TraceIdentifier;
            return new BadRequestObjectResult(problem)
            {
                ContentTypes = { "application/problem+json" },
            };
        };
    });
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.AddSecurityDefinition("Bearer", new Microsoft.OpenApi.Models.OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = Microsoft.OpenApi.Models.SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = Microsoft.OpenApi.Models.ParameterLocation.Header,
        Description = "Escribe solo el JWT. Swagger enviará el encabezado Authorization: Bearer <token>.",
    });
    options.OperationFilter<SwaggerAuthorizationOperationFilter>();
    options.IncludeXmlComments(Path.Combine(
        AppContext.BaseDirectory,
        $"{Assembly.GetExecutingAssembly().GetName().Name}.xml"));
});
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddScoped<ITicketService, TicketService>();
builder.Services.AddTicketAuthentication(builder.Configuration, builder.Environment);
var origins = builder.Configuration.GetSection("Cors:Origins").GetChildren()
    .Select(section => section.Value)
    .Where(value => !string.IsNullOrWhiteSpace(value))
    .Cast<string>()
    .ToArray();
if (origins.Length == 0)
    throw new InvalidOperationException("Cors:Origins must contain at least one allowed origin.");
builder.Services.AddCors(options => options.AddPolicy(ApiConstants.CorsPolicy, policy =>
{
    policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
}));

var app = builder.Build();
app.UseMiddleware<ExceptionMiddleware>();
app.UseSwagger();
app.UseSwaggerUI();
app.UseCors(ApiConstants.CorsPolicy);
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
using (var scope = app.Services.CreateScope())
{
    var initializeSchema = builder.Configuration.GetValue("Database:InitializeSchema", true);
    var initializeData = builder.Configuration.GetValue("Database:InitializeData", initializeSchema);
    await DatabaseInitializer.InitializeAsync(
        scope.ServiceProvider.GetRequiredService<TicketsDbContext>(),
        initializeSchema,
        initializeData);
}
app.Run();

public partial class Program { }
