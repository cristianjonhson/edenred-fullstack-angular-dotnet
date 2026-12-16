using Microsoft.EntityFrameworkCore;
using SupportTickets.Domain;

namespace SupportTickets.Infrastructure;

public static class DatabaseInitializer
{
    public static async Task InitializeAsync(TicketsDbContext db, bool initializeSchema)
    {
        if (initializeSchema)
            await db.Database.MigrateAsync();

        await LinkLegacyAuthorsAsync(db);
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

    private static async Task LinkLegacyAuthorsAsync(TicketsDbContext db)
    {
        var tickets = await db.Tickets.Where(ticket => ticket.CreatedByUserId == null).ToListAsync();
        var comments = await db.Comments.Where(comment => comment.CreatedByUserId == null).ToListAsync();
        foreach (var legacyAuthor in tickets.Select(ticket => ticket.CreatedBy)
                     .Concat(comments.Select(comment => comment.CreatedBy))
                     .Where(value => !string.IsNullOrWhiteSpace(value))
                     .Distinct(StringComparer.OrdinalIgnoreCase))
        {
            var user = await db.Users.SingleOrDefaultAsync(item => item.Subject == legacyAuthor);
            if (user is null)
            {
                user = new User(legacyAuthor, legacyAuthor, legacyAuthor, UserRole.Agent);
                await db.Users.AddAsync(user);
            }

            foreach (var ticket in tickets.Where(ticket => string.Equals(ticket.CreatedBy, legacyAuthor, StringComparison.OrdinalIgnoreCase)))
                ticket.LinkAuthor(user);
            foreach (var comment in comments.Where(comment => string.Equals(comment.CreatedBy, legacyAuthor, StringComparison.OrdinalIgnoreCase)))
                comment.LinkAuthor(user);
        }

        if (tickets.Count > 0 || comments.Count > 0)
            await db.SaveChangesAsync();
    }
}
