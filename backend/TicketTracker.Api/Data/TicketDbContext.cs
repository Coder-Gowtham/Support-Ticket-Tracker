using Microsoft.EntityFrameworkCore;
using TicketTracker.Api.Models;

namespace TicketTracker.Api.Data;

public class TicketDbContext : DbContext
{
    public TicketDbContext(DbContextOptions<TicketDbContext> options) : base(options)
    {
    }

    public DbSet<Ticket> Tickets => Set<Ticket>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Ticket>(ticket =>
        {
            ticket.Property(t => t.Title).HasMaxLength(120);
            ticket.Property(t => t.Description).HasMaxLength(4000);

            // Store readable text instead of the enums' numbers.
            ticket.Property(t => t.Status)
                .HasConversion(status => TicketEnumText.FromStatus(status), text => TicketEnumText.ToStatus(text))
                .HasMaxLength(20);
            ticket.Property(t => t.Priority)
                .HasConversion(priority => TicketEnumText.FromPriority(priority), text => TicketEnumText.ToPriority(text))
                .HasMaxLength(20);

            // Make the database reject invalid values, even if they don't come from this API.
            ticket.ToTable(table =>
            {
                table.HasCheckConstraint("CK_Tickets_Status", "[Status] IN (N'open', N'in_progress', N'closed')");
                table.HasCheckConstraint("CK_Tickets_Priority", "[Priority] IN (N'low', N'medium', N'high')");
            });
        });
    }
}
