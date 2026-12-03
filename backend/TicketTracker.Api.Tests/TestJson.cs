using System.Text.Json;
using System.Text.Json.Serialization;

namespace TicketTracker.Api.Tests;

// The JSON format the API uses: names such as "created_at" and enum values such as "in_progress".
public static class TestJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web)
    {
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.SnakeCaseLower) }
    };
}
