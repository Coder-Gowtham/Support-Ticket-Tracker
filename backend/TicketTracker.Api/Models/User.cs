namespace TicketTracker.Api.Models;

// Someone who can log in. Tickets are shared, so tickets don't link to users.
public class User
{
    public int Id { get; set; }

    // Stored in lower case, so "Ann@Example.com" and "ann@example.com" are the same account.
    public required string Email { get; set; }

    // A salted hash made by PasswordHasher. The password itself is never stored.
    public required string PasswordHash { get; set; }

    public required DateTimeOffset CreatedAt { get; set; }
}
