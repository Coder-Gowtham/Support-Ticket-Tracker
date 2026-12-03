using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using TicketTracker.Api.Dtos;

namespace TicketTracker.Api.Tests;

[Collection("Api")]
public class AuthApiTests
{
    private readonly TicketApiFactory _factory;

    public AuthApiTests(TicketApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Tickets_WithoutToken_Return401ProblemDetails()
    {
        var response = await _factory.CreateClient().GetAsync("/api/tickets");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Tickets_WithChangedToken_Return401()
    {
        // A token is header.payload.signature. Change the first character of the signature,
        // as someone editing a token would.
        var token = _factory.AccessToken;
        var i = token.LastIndexOf('.') + 1;
        var changed = token[..i] + (token[i] == 'A' ? 'B' : 'A') + token[(i + 1)..];
        var client = _factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", changed);

        var response = await client.GetAsync("/api/tickets");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Register_ThenLogin_ReturnsTokenThatOpensTickets()
    {
        var client = _factory.CreateClient();

        var register = await client.PostAsJsonAsync(
            "/api/auth/register", new { email = "  New.User@Example.com ", password = "Correct-horse-1" }, TestJson.Options);
        Assert.Equal(HttpStatusCode.Created, register.StatusCode);
        var registered = await register.Content.ReadFromJsonAsync<AuthResponse>(TestJson.Options);
        Assert.Equal("new.user@example.com", registered!.Email);

        // A different capitalisation of the same email logs in to the same account.
        var login = await client.PostAsJsonAsync(
            "/api/auth/login", new { email = "NEW.USER@example.com", password = "Correct-horse-1" }, TestJson.Options);
        Assert.Equal(HttpStatusCode.OK, login.StatusCode);
        var loggedIn = await login.Content.ReadFromJsonAsync<AuthResponse>(TestJson.Options);
        Assert.True(loggedIn!.ExpiresAt > DateTimeOffset.UtcNow);

        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", loggedIn.AccessToken);
        var tickets = await client.GetAsync("/api/tickets");
        Assert.Equal(HttpStatusCode.OK, tickets.StatusCode);
    }

    [Fact]
    public async Task Login_WrongPasswordOrUnknownEmail_Returns401WithSameMessage()
    {
        var client = _factory.CreateClient();

        var wrongPassword = await client.PostAsJsonAsync(
            "/api/auth/login", new { email = "tester@example.com", password = "Wrong-password-1" }, TestJson.Options);
        var unknownEmail = await client.PostAsJsonAsync(
            "/api/auth/login", new { email = "nobody@example.com", password = "Test-password-1" }, TestJson.Options);

        Assert.Equal(HttpStatusCode.Unauthorized, wrongPassword.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, unknownEmail.StatusCode);
        // The same answer for both, so login can't be used to find out which emails have accounts.
        var first = await wrongPassword.Content.ReadFromJsonAsync<ProblemDetails>();
        var second = await unknownEmail.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("Email or password is incorrect.", first!.Detail);
        Assert.Equal(first.Detail, second!.Detail);
    }

    [Fact]
    public async Task Register_ExistingEmail_Returns409()
    {
        var response = await _factory.CreateClient().PostAsJsonAsync(
            "/api/auth/register", new { email = "TESTER@example.com", password = "Another-password-1" }, TestJson.Options);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
    }
}
