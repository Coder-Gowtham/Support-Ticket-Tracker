using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using TicketTracker.Api.Data;
using TicketTracker.Api.Dtos;
using TicketTracker.Api.Models;

namespace TicketTracker.Api.Tests;

// Each test sends real HTTP requests to the API, which uses the SQL Server test database.
public class TicketsApiTests : IClassFixture<TicketApiFactory>, IAsyncLifetime
{
    // The JSON format the API uses: names such as "created_at" and enum values such as "in_progress".
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) }
    };

    private readonly TicketApiFactory _factory;
    private readonly HttpClient _client;

    // xUnit creates a new instance of this class for every test, passing in the shared factory.
    public TicketsApiTests(TicketApiFactory factory)
    {
        _factory = factory;
        _client = factory.CreateClient();
    }

    // Runs before each test, so every test starts with no tickets.
    public async Task InitializeAsync()
    {
        using var scope = _factory.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<TicketDbContext>();
        await db.Tickets.ExecuteDeleteAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;

    [Fact]
    public async Task Create_ValidTicket_Returns201AndSavesIt()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/tickets", new { title = "  Printer offline  ", description = "Floor 2", priority = "high" }, Json);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var created = await response.Content.ReadFromJsonAsync<TicketResponse>(Json);
        Assert.NotNull(created);
        Assert.Equal("Printer offline", created.Title);
        Assert.Equal("Floor 2", created.Description);
        Assert.Equal(TicketStatus.Open, created.Status);
        Assert.Equal(TicketPriority.High, created.Priority);
        Assert.Equal(created.CreatedAt, created.UpdatedAt);

        // The Location header points to the new ticket. Reading it back from the database gives the same data.
        var saved = await _client.GetFromJsonAsync<TicketResponse>(response.Headers.Location, Json);
        Assert.Equal(created, saved);
    }

    [Fact]
    public async Task Create_BlankTitle_Returns400WithTitleError()
    {
        var response = await _client.PostAsJsonAsync("/api/tickets", new { title = "   ", priority = "low" }, Json);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        var problem = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotNull(problem);
        Assert.Equal(["Title is required."], problem.Errors["title"]);

        // Nothing was saved.
        var list = await GetList("/api/tickets");
        Assert.Equal(0, list.TotalCount);
    }

    [Fact]
    public async Task List_FiltersByStatusAndSearchesTitle()
    {
        var openPrinter = await CreateTicket("Printer offline", "high");
        var closedPrinter = await CreateTicket("Printer jammed", "low");
        await CreateTicket("Login page broken", "medium");
        await ChangeStatus(closedPrinter.Id, "closed");

        // Only the open ticket with "printer" in its title. The search ignores case.
        var list = await GetList("/api/tickets?status=open&search=PRINTER");

        Assert.Equal(1, list.TotalCount);
        var ticket = Assert.Single(list.Items);
        Assert.Equal(openPrinter.Id, ticket.Id);
    }

    [Fact]
    public async Task List_ReturnsPagesNewestFirst()
    {
        var first = await CreateTicket("First", "low");
        var second = await CreateTicket("Second", "low");
        var third = await CreateTicket("Third", "low");

        var page1 = await GetList("/api/tickets?page=1&page_size=2");
        var page2 = await GetList("/api/tickets?page=2&page_size=2");

        Assert.Equal(new[] { third.Id, second.Id }, page1.Items.Select(t => t.Id));
        Assert.Equal(3, page1.TotalCount);
        Assert.Equal(2, page1.TotalPages);
        Assert.Equal(first.Id, Assert.Single(page2.Items).Id);
    }

    [Fact]
    public async Task Summary_CountsTicketsPerStatusAndPriority()
    {
        await CreateTicket("A", "high");
        await CreateTicket("B", "high");
        var c = await CreateTicket("C", "low");
        await ChangeStatus(c.Id, "in_progress");

        var summary = await _client.GetFromJsonAsync<TicketSummaryResponse>("/api/tickets/summary", Json);

        // Records with the same values are equal, so one Assert checks every count, including zeros.
        var expected = new TicketSummaryResponse(
            Total: 3,
            ByStatus: new StatusCounts(Open: 2, InProgress: 1, Closed: 0),
            ByPriority: new PriorityCounts(Low: 1, Medium: 0, High: 2));
        Assert.Equal(expected, summary);
    }

    private async Task<TicketResponse> CreateTicket(string title, string priority)
    {
        var response = await _client.PostAsJsonAsync("/api/tickets", new { title, priority }, Json);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<TicketResponse>(Json))!;
    }

    private async Task ChangeStatus(int id, string status)
    {
        var response = await _client.PatchAsJsonAsync($"/api/tickets/{id}/status", new { status }, Json);
        response.EnsureSuccessStatusCode();
    }

    private async Task<PagedResponse<TicketResponse>> GetList(string url) =>
        (await _client.GetFromJsonAsync<PagedResponse<TicketResponse>>(url, Json))!;
}
