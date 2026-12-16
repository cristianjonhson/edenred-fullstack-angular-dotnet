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
        var users = await db.Users.ToListAsync();
        var legacyAuthors = tickets.Select(ticket => ticket.CreatedBy)
            .Concat(comments.Select(comment => comment.CreatedBy))
            .Where(value => !string.IsNullOrWhiteSpace(value))
            .Select(NormalizeAuthor)
            .Distinct(StringComparer.Ordinal)
            .ToList();

        foreach (var legacyAuthor in legacyAuthors)
        {
            var matches = users.Where(user => NormalizeAuthor(user.Subject) == legacyAuthor).ToList();
            if (matches.Count != 1)
                continue;

            var user = matches[0];

            foreach (var ticket in tickets.Where(ticket => NormalizeAuthor(ticket.CreatedBy) == legacyAuthor))
                ticket.LinkAuthor(user);
            foreach (var comment in comments.Where(comment => NormalizeAuthor(comment.CreatedBy) == legacyAuthor))
                comment.LinkAuthor(user);
        }

        if (tickets.Count > 0 || comments.Count > 0)
            await db.SaveChangesAsync();
    }

    private static string NormalizeAuthor(string value)
        => value.Trim().ToUpperInvariant();
}
