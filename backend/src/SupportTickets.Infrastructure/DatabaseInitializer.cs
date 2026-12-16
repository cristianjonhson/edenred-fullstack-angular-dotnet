using Microsoft.EntityFrameworkCore;
using SupportTickets.Domain;

namespace SupportTickets.Infrastructure;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(
        TicketsDbContext db,
        bool initializeSchema,
        bool initializeData)
    {
        if (initializeSchema)
            await db.Database.MigrateAsync();

        if (!initializeData)
            return;

        if (await db.Tickets.AnyAsync())
            return;

        var seedUser = new User(
            "seed-user",
            "seed@company.test",
            "Seed User",
            UserRole.Agent);
        await db.Users.AddAsync(seedUser);
        db.Tickets.Add(new Ticket(
            "Printer not working",
            "The finance printer does not respond to print jobs.",
            TicketPriority.Medium,
            seedUser));
        await db.SaveChangesAsync();
    }

}
