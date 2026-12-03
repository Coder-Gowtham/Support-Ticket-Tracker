using System.Text;
using Microsoft.IdentityModel.Tokens;

namespace TicketTracker.Api.Auth;

// Settings from the "Jwt" configuration section. The key comes from an environment variable (Jwt__Key).
public class JwtOptions
{
    public const string SectionName = "Jwt";

    // Who created the token, and who it is for. The API checks both when a token comes back.
    public string Issuer { get; init; } = "";
    public string Audience { get; init; } = "";

    // The secret used to sign tokens. Anyone who knows it can create valid tokens.
    public string Key { get; init; } = "";

    public int ExpiryMinutes { get; init; } = 60;

    // HMAC-SHA256 needs a key of at least 256 bits (32 bytes).
    public SymmetricSecurityKey CreateSigningKey() => new(Encoding.UTF8.GetBytes(Key));

    // Stop at startup with a clear message instead of failing on the first login.
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(Issuer) || string.IsNullOrWhiteSpace(Audience))
        {
            throw new InvalidOperationException("Jwt:Issuer and Jwt:Audience must be configured.");
        }
        if (Encoding.UTF8.GetByteCount(Key) < 32)
        {
            throw new InvalidOperationException("Jwt:Key must be at least 32 characters. Set JWT_SIGNING_KEY in .env.");
        }
        if (ExpiryMinutes <= 0)
        {
            throw new InvalidOperationException("Jwt:ExpiryMinutes must be greater than 0.");
        }
    }
}
