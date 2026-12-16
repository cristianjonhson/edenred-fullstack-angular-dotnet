using Microsoft.EntityFrameworkCore;
using SupportTickets.Domain;

namespace SupportTickets.Infrastructure;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(TicketsDbContext db, bool initializeSchema)
    {
        if (initializeSchema)
            await db.Database.MigrateAsync();

        if (await db.Tickets.AnyAsync())
            return;

        db.Tickets.Add(new Ticket(
            "Printer not working",
            "The finance printer does not respond to print jobs.",
            TicketPriority.Medium,
            "seed@company.test"));
        await db.SaveChangesAsync();
    }
}
