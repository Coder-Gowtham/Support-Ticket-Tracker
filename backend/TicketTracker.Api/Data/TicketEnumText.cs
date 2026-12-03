using TicketTracker.Api.Models;

namespace TicketTracker.Api.Data;

// Converts enum values to and from the text stored in the database.
public static class TicketEnumText
{
    public static string FromStatus(TicketStatus status) => status switch
    {
        TicketStatus.Open => "open",
        TicketStatus.InProgress => "in_progress",
        TicketStatus.Closed => "closed",
        _ => throw new ArgumentOutOfRangeException(nameof(status), status, "Unknown ticket status.")
    };

    public static TicketStatus ToStatus(string text) =>
        TryParseStatus(text, out var status)
            ? status
            : throw new ArgumentOutOfRangeException(nameof(text), text, "Unknown ticket status.");

    // Returns false instead of throwing, for checking user input such as ?status=...
    public static bool TryParseStatus(string? text, out TicketStatus status)
    {
        switch (text)
        {
            case "open":
                status = TicketStatus.Open;
                return true;
            case "in_progress":
                status = TicketStatus.InProgress;
                return true;
            case "closed":
                status = TicketStatus.Closed;
                return true;
            default:
                status = default;
                return false;
        }
    }

    public static string FromPriority(TicketPriority priority) => priority switch
    {
        TicketPriority.Low => "low",
        TicketPriority.Medium => "medium",
        TicketPriority.High => "high",
        _ => throw new ArgumentOutOfRangeException(nameof(priority), priority, "Unknown ticket priority.")
    };

    public static TicketPriority ToPriority(string text) => text switch
    {
        "low" => TicketPriority.Low,
        "medium" => TicketPriority.Medium,
        "high" => TicketPriority.High,
        _ => throw new ArgumentOutOfRangeException(nameof(text), text, "Unknown ticket priority.")
    };
}
