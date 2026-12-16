using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using SupportTickets.Domain;
using SupportTickets.Infrastructure;
using Xunit;

namespace SupportTickets.Tests;

public sealed class UserPersistenceTests
{
    [Fact]
    public async Task Ticket_and_comment_keep_foreign_key_authors()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<TicketsDbContext>()
            .UseSqlite(connection)
            .Options;

        await using (var db = new TicketsDbContext(options))
        {
            await db.Database.MigrateAsync();
            var user = new User("subject-1", "agent@example.test", "Agent", UserRole.Agent);
            var ticket = new Ticket("Linked ticket", "A ticket with a persisted author.", TicketPriority.High, user);
            var comment = new Comment(ticket.Id, "Linked comment", user);
            db.Users.Add(user);
            db.Tickets.Add(ticket);
            db.Comments.Add(comment);
            await db.SaveChangesAsync();
        }

        await using (var db = new TicketsDbContext(options))
        {
            var ticket = await db.Tickets.Include(item => item.CreatedByUser).SingleAsync();
            var comment = await db.Comments.Include(item => item.CreatedByUser).SingleAsync();

            Assert.Equal("subject-1", ticket.CreatedByUser!.Subject);
            Assert.Equal(ticket.CreatedByUserId, comment.CreatedByUserId);
            Assert.Equal("Agent", ticket.CreatedByUser.Role.ToString());
        }
    }
}
