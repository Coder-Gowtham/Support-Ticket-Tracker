namespace TicketTracker.Api.Models;

public class Ticket
{
    // SQL Server generates this value.
    public int Id { get; set; }

    public required string Title { get; set; }

    public string? Description { get; set; }

    public required TicketStatus Status { get; set; }

    public required TicketPriority Priority { get; set; }

    // DateTimeOffset keeps the UTC offset, so browsers can convert the time correctly.
    public required DateTimeOffset CreatedAt { get; set; }

    public required DateTimeOffset UpdatedAt { get; set; }
}
