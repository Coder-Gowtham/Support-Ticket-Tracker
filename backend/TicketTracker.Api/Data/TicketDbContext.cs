using Microsoft.EntityFrameworkCore;

namespace TicketTracker.Api.Data;

public class TicketDbContext : DbContext
{
    public TicketDbContext(DbContextOptions<TicketDbContext> options) : base(options)
    {
    }
}
