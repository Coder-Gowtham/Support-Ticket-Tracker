using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TicketTracker.Api.Data;

namespace TicketTracker.Api.Tests;

// Starts the real API in the test process, using the connection string from the
// environment. Created once and shared by all the tests in a class.
public class TicketApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // Runs once before the tests: recreates the test database from the migrations.
    public async Task InitializeAsync()
    {
        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TicketDbContext>();

        // Safety check: never delete a database that isn't meant for tests.
        var databaseName = db.Database.GetDbConnection().Database;
        if (!databaseName.EndsWith("_Tests", StringComparison.Ordinal))
        {
            throw new InvalidOperationException(
                $"Tests must use a database whose name ends with _Tests, not '{databaseName}'.");
        }

        await db.Database.EnsureDeletedAsync();
        await db.Database.MigrateAsync();
    }

    // WebApplicationFactory already has a DisposeAsync that stops the API, so this one,
    // required by xUnit's IAsyncLifetime, is written separately and does nothing.
    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;
}
