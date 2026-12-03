using TicketTracker.Api.Models;

namespace TicketTracker.Api.Dtos;

public record UpdateTicketStatusRequest
{
    public required TicketStatus Status { get; init; }
}
