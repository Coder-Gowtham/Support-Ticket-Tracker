using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi;
using TicketTracker.Api.Auth;
using TicketTracker.Api.Data;
using TicketTracker.Api.Models;
using TicketTracker.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Stop at startup with a clear message if the connection string is missing.
var connectionString = builder.Configuration.GetConnectionString("TicketDb")
    ?? throw new InvalidOperationException("Connection string 'TicketDb' is not configured.");

// JWT settings. Validate() stops startup if the signing key is missing or too short.
var jwt = builder.Configuration.GetSection(JwtOptions.SectionName).Get<JwtOptions>() ?? new JwtOptions();
jwt.Validate();

// Register services. ASP.NET Core passes them to the classes that need them.
builder.Services.AddControllers(options =>
    {
        // Name fields in validation errors as in the JSON ("title"), not as in C# ("Title").
        options.ModelMetadataDetailsProviders.Add(
            new SystemTextJsonValidationMetadataProvider(JsonNamingPolicy.SnakeCaseLower));
    })
    .AddJsonOptions(options => ConfigureJson(options.JsonSerializerOptions));
// The OpenAPI document reads these separate settings, so they must match the controllers' settings.
builder.Services.ConfigureHttpJsonOptions(options => ConfigureJson(options.SerializerOptions));
// Return errors in the standard ProblemDetails format.
builder.Services.AddProblemDetails();
builder.Services.AddOpenApi(options =>
{
    // Set the name and description shown at the top of the Swagger page.
    options.AddDocumentTransformer((document, context, cancellationToken) =>
    {
        document.Info.Title = "Ticket Tracker API";
        document.Info.Description = "Create, list, update and delete support tickets. "
            + "Register or log in, then select Authorize and paste the access_token.";

        // Describe the login scheme, so the Swagger page shows an Authorize button.
        document.Components ??= new OpenApiComponents();
        document.Components.SecuritySchemes ??= new Dictionary<string, IOpenApiSecurityScheme>();
        document.Components.SecuritySchemes["Bearer"] = new OpenApiSecurityScheme
        {
            Type = SecuritySchemeType.Http,
            Scheme = "bearer",
            BearerFormat = "JWT"
        };
        return Task.CompletedTask;
    });

    // Mark the routes that need a token, so Swagger sends it and shows a lock icon.
    options.AddOperationTransformer((operation, context, cancellationToken) =>
    {
        var metadata = context.Description.ActionDescriptor.EndpointMetadata;
        if (metadata.OfType<IAuthorizeData>().Any() && !metadata.OfType<IAllowAnonymous>().Any())
        {
            operation.Security ??= [];
            operation.Security.Add(new OpenApiSecurityRequirement
            {
                [new OpenApiSecuritySchemeReference("Bearer", context.Document)] = []
            });
            operation.Responses ??= new OpenApiResponses();
            operation.Responses.TryAdd("401", new OpenApiResponse { Description = "Not logged in, or the token has expired." });
        }
        return Task.CompletedTask;
    });
});
builder.Services.AddDbContext<TicketDbContext>(options => options.UseSqlServer(connectionString));
// Scoped: one TicketService per request, matching the DbContext it uses.
builder.Services.AddScoped<TicketService>();

// Authentication: read the token from "Authorization: Bearer <token>" and check it.
builder.Services.AddSingleton(jwt);
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
builder.Services.AddScoped<AuthService>();
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            // Accept only tokens this API signed, for this app, that haven't expired.
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = jwt.CreateSigningKey(),
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            // Allow 30 seconds of clock difference instead of the default 5 minutes.
            ClockSkew = TimeSpan.FromSeconds(30)
        };
    });
// Authorization: decides who may use each route. [Authorize] on a controller means "logged in".
builder.Services.AddAuthorization();
builder.Services.AddHealthChecks().AddDbContextCheck<TicketDbContext>();

var app = builder.Build();

// Turn unhandled errors into a 500 ProblemDetails response without internal details.
app.UseExceptionHandler();
// Give empty error responses, such as 404 for an unknown URL, a ProblemDetails body.
app.UseStatusCodePages();

// Who is calling (from the token), then whether they may use the route. The order matters.
app.UseAuthentication();
app.UseAuthorization();

// Choose which URLs the API responds to.
if (app.Environment.IsDevelopment())
{
    // The API description, at /openapi/v1.json.
    app.MapOpenApi();
    // A page at /swagger that shows that description and lets you send requests.
    app.UseSwaggerUI(options =>
    {
        options.SwaggerEndpoint("/openapi/v1.json", "Ticket Tracker API v1");
        options.DocumentTitle = "Ticket Tracker API";
    });
}

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();

// JSON settings shared by the controllers and the OpenAPI document.
static void ConfigureJson(JsonSerializerOptions json)
{
    // JSON names such as "created_at", matching the assessment's data model.
    json.PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower;
    // Enums as text such as "in_progress". Numbers such as 1 are rejected.
    json.Converters.Add(new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower, allowIntegerValues: false));
}
