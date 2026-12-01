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

    public static TicketStatus ToStatus(string text) => text switch
    {
        "open" => TicketStatus.Open,
        "in_progress" => TicketStatus.InProgress,
        "closed" => TicketStatus.Closed,
        _ => throw new ArgumentOutOfRangeException(nameof(text), text, "Unknown ticket status.")
    };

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
