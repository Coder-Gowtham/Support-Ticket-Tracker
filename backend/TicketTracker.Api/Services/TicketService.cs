using Microsoft.EntityFrameworkCore;
using TicketTracker.Api.Data;
using TicketTracker.Api.Dtos;
using TicketTracker.Api.Models;

namespace TicketTracker.Api.Services;

// Ticket logic. Methods return null or false when the ticket doesn't exist,
// and the controller turns that into a 404 response.
public class TicketService
{
    private readonly TicketDbContext _db;

    public TicketService(TicketDbContext db)
    {
        _db = db;
    }

    public async Task<PagedResponse<TicketResponse>> ListAsync(
        TicketStatus? status, string? search, int page, int pageSize, CancellationToken cancellationToken)
    {
        // Builds the query step by step. Nothing is sent to SQL Server until CountAsync or ToListAsync.
        IQueryable<Ticket> query = _db.Tickets.AsNoTracking();

        if (status is TicketStatus wantedStatus)
        {
            query = query.Where(t => t.Status == wantedStatus);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var text = search.Trim();
            query = query.Where(t => t.Title.Contains(text));
        }

        var totalCount = await query.CountAsync(cancellationToken);

        // Newest first. Sorting by Id as well keeps the order stable between pages.
        var tickets = await query
            .OrderByDescending(t => t.CreatedAt)
            .ThenByDescending(t => t.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var items = tickets.Select(TicketResponse.FromEntity).ToList();
        return new PagedResponse<TicketResponse>(items, page, pageSize, totalCount);
    }

    public async Task<TicketResponse?> GetAsync(int id, CancellationToken cancellationToken)
    {
        var ticket = await _db.Tickets.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        return ticket is null ? null : TicketResponse.FromEntity(ticket);
    }

    public async Task<TicketResponse> CreateAsync(SaveTicketRequest request, CancellationToken cancellationToken)
    {
        var now = DateTimeOffset.UtcNow;
        var ticket = new Ticket
        {
            Title = request.Title.Trim(),
            Description = CleanDescription(request.Description),
            Status = TicketStatus.Open,
            Priority = request.Priority,
            CreatedAt = now,
            UpdatedAt = now
        };

        _db.Tickets.Add(ticket);
        // Runs the INSERT. SQL Server generates the Id, and EF Core copies it into ticket.Id.
        await _db.SaveChangesAsync(cancellationToken);
        return TicketResponse.FromEntity(ticket);
    }

    public async Task<TicketResponse?> UpdateAsync(int id, SaveTicketRequest request, CancellationToken cancellationToken)
    {
        // No AsNoTracking here: EF Core must track the ticket to save changes to it.
        var ticket = await _db.Tickets.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (ticket is null)
        {
            return null;
        }

        ticket.Title = request.Title.Trim();
        ticket.Description = CleanDescription(request.Description);
        ticket.Priority = request.Priority;
        ticket.UpdatedAt = DateTimeOffset.UtcNow;

        // Runs an UPDATE for the columns that changed.
        await _db.SaveChangesAsync(cancellationToken);
        return TicketResponse.FromEntity(ticket);
    }

    public async Task<TicketResponse?> UpdateStatusAsync(int id, TicketStatus status, CancellationToken cancellationToken)
    {
        var ticket = await _db.Tickets.FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
        if (ticket is null)
        {
            return null;
        }

        // Only change UpdatedAt if the status actually changes.
        if (ticket.Status != status)
        {
            ticket.Status = status;
            ticket.UpdatedAt = DateTimeOffset.UtcNow;
            await _db.SaveChangesAsync(cancellationToken);
        }

        return TicketResponse.FromEntity(ticket);
    }

    public async Task<bool> DeleteAsync(int id, CancellationToken cancellationToken)
    {
        // Runs one DELETE without loading the ticket first. Returns how many rows were deleted.
        var deleted = await _db.Tickets.Where(t => t.Id == id).ExecuteDeleteAsync(cancellationToken);
        return deleted > 0;
    }

    public async Task<TicketSummaryResponse> GetSummaryAsync(CancellationToken cancellationToken)
    {
        // Each query runs as SELECT ..., COUNT(*) ... GROUP BY in SQL Server,
        // so only the counts come back, not the tickets.
        var byStatus = await _db.Tickets
            .GroupBy(t => t.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Status, x => x.Count, cancellationToken);

        var byPriority = await _db.Tickets
            .GroupBy(t => t.Priority)
            .Select(g => new { Priority = g.Key, Count = g.Count() })
            .ToDictionaryAsync(x => x.Priority, x => x.Count, cancellationToken);

        // A value with no tickets has no group, so GetValueOrDefault gives 0.
        return new TicketSummaryResponse(
            Total: byStatus.Values.Sum(),
            ByStatus: new StatusCounts(
                byStatus.GetValueOrDefault(TicketStatus.Open),
                byStatus.GetValueOrDefault(TicketStatus.InProgress),
                byStatus.GetValueOrDefault(TicketStatus.Closed)),
            ByPriority: new PriorityCounts(
                byPriority.GetValueOrDefault(TicketPriority.Low),
                byPriority.GetValueOrDefault(TicketPriority.Medium),
                byPriority.GetValueOrDefault(TicketPriority.High)));
    }

    // Stores a blank description as null, so there is one way to say "no description".
    private static string? CleanDescription(string? description) =>
        string.IsNullOrWhiteSpace(description) ? null : description.Trim();
}
