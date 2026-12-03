using System.ComponentModel.DataAnnotations;
using TicketTracker.Api.Models;

namespace TicketTracker.Api.Dtos;

// The data accepted when creating a ticket or updating its details.
public record SaveTicketRequest
{
    // Required also rejects empty and whitespace-only titles.
    [Required(ErrorMessage = "Title is required.")]
    [StringLength(120, ErrorMessage = "Title must be 120 characters or fewer.")]
    public required string Title { get; init; }

    [StringLength(4000, ErrorMessage = "Description must be 4,000 characters or fewer.")]
    public string? Description { get; init; }

    public required TicketPriority Priority { get; init; }
}
