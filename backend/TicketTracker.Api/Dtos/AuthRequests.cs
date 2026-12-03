using System.ComponentModel.DataAnnotations;

namespace TicketTracker.Api.Dtos;

public record RegisterRequest
{
    [Required(ErrorMessage = "Email is required.")]
    [EmailAddress(ErrorMessage = "Enter a valid email address.")]
    [StringLength(256, ErrorMessage = "Email must be 256 characters or fewer.")]
    public required string Email { get; init; }

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be 8 to 100 characters.")]
    public required string Password { get; init; }
}

// No minimum length here: a wrong password should get the same "incorrect" answer as any other.
public record LoginRequest
{
    [Required(ErrorMessage = "Email is required.")]
    [StringLength(256, ErrorMessage = "Email must be 256 characters or fewer.")]
    public required string Email { get; init; }

    [Required(ErrorMessage = "Password is required.")]
    [StringLength(100, ErrorMessage = "Password must be 100 characters or fewer.")]
    public required string Password { get; init; }
}

// Sent after a successful register or login. The browser sends access_token back in the Authorization header.
public record AuthResponse(string AccessToken, DateTimeOffset ExpiresAt, string Email);
