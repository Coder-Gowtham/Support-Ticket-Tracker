using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc.ModelBinding.Metadata;
using Microsoft.EntityFrameworkCore;
using TicketTracker.Api.Data;
using TicketTracker.Api.Services;

var builder = WebApplication.CreateBuilder(args);

// Stop at startup with a clear message if the connection string is missing.
var connectionString = builder.Configuration.GetConnectionString("TicketDb")
    ?? throw new InvalidOperationException("Connection string 'TicketDb' is not configured.");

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
builder.Services.AddOpenApi();
builder.Services.AddDbContext<TicketDbContext>(options => options.UseSqlServer(connectionString));
// Scoped: one TicketService per request, matching the DbContext it uses.
builder.Services.AddScoped<TicketService>();
builder.Services.AddHealthChecks().AddDbContextCheck<TicketDbContext>();

var app = builder.Build();

// Turn unhandled errors into a 500 ProblemDetails response without internal details.
app.UseExceptionHandler();
// Give empty error responses, such as 404 for an unknown URL, a ProblemDetails body.
app.UseStatusCodePages();

// Choose which URLs the API responds to.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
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
