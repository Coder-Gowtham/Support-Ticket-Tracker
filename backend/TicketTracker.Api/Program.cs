using Microsoft.EntityFrameworkCore;
using TicketTracker.Api.Data;

var builder = WebApplication.CreateBuilder(args);

// Stop at startup with a clear message if the connection string is missing.
var connectionString = builder.Configuration.GetConnectionString("TicketDb")
    ?? throw new InvalidOperationException("Connection string 'TicketDb' is not configured.");

// Register services. ASP.NET Core passes them to the classes that need them.
builder.Services.AddControllers();
builder.Services.AddOpenApi();
builder.Services.AddDbContext<TicketDbContext>(options => options.UseSqlServer(connectionString));
builder.Services.AddHealthChecks().AddDbContextCheck<TicketDbContext>();

var app = builder.Build();

// Choose which URLs the API responds to.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapControllers();
app.MapHealthChecks("/health");

app.Run();
