using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TicketTracker.Api.Data;
using TicketTracker.Api.Dtos;

namespace TicketTracker.Api.Tests;

// Starts the real API in the test process, using the connection string from the
// environment. Created once and shared by all the test classes in the "Api" collection.
public class TicketApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    // A signing key used only by the tests, so they don't need the real one from .env.
    private const string TestSigningKey = "test-only-signing-key-0123456789-abcdefghij";

    // A token for a user registered at the start, for tests that need to be logged in.
    public string AccessToken { get; private set; } = "";

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseSetting("Jwt:Key", TestSigningKey);
    }

    // Runs once before the tests: recreates the test database from the migrations, then registers a user.
    public async Task InitializeAsync()
    {
        using (var scope = Services.CreateScope())
        {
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

        var response = await CreateClient().PostAsJsonAsync(
            "/api/auth/register", new { email = "tester@example.com", password = "Test-password-1" }, TestJson.Options);
        response.EnsureSuccessStatusCode();
        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(TestJson.Options);
        AccessToken = auth!.AccessToken;
    }

    // An HTTP client that sends the test user's token with every request.
    public HttpClient CreateLoggedInClient()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", AccessToken);
        return client;
    }

    // WebApplicationFactory already has a DisposeAsync that stops the API, so this one,
    // required by xUnit's IAsyncLifetime, is written separately and does nothing.
    Task IAsyncLifetime.DisposeAsync() => Task.CompletedTask;
}

// Test classes in this collection share one TicketApiFactory and run one after another,
// so they never recreate or change the test database at the same time.
[CollectionDefinition("Api")]
public class ApiCollection : ICollectionFixture<TicketApiFactory>;
