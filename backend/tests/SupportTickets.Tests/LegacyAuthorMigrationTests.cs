using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using SupportTickets.Infrastructure;
using SupportTickets.Domain;
using Xunit;

namespace SupportTickets.Tests;

public sealed class LegacyAuthorMigrationTests
{
    [Fact]
    public async Task Preserves_all_historical_authors_without_automatic_linking()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<TicketsDbContext>()
            .UseSqlite(connection)
            .Options;
        var knownTicketId = Guid.NewGuid();
        var repeatedCaseTicketId = Guid.NewGuid();
        var unknownTicketId = Guid.NewGuid();
        var identifierTicketId = Guid.NewGuid();
        var blankTicketId = Guid.NewGuid();
        var knownCommentId = Guid.NewGuid();
        var unknownCommentId = Guid.NewGuid();
        var now = DateTime.UtcNow;

        await using (var db = new TicketsDbContext(options))
        {
            await db.Database.GetService<IMigrator>().MigrateAsync("20261216173658_InitialCreate");
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Tickets (Id, Title, Description, Priority, Status, CreatedAt, UpdatedAt, CreatedBy) VALUES ({knownTicketId}, 'Known author', 'A legacy ticket with a known author.', 1, 0, {now}, {now}, ' Existing@Example.test ')");
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Tickets (Id, Title, Description, Priority, Status, CreatedAt, UpdatedAt, CreatedBy) VALUES ({repeatedCaseTicketId}, 'Repeated case', 'A legacy ticket with a repeated case author.', 1, 0, {now}, {now}, 'existing@example.test')");
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Tickets (Id, Title, Description, Priority, Status, CreatedAt, UpdatedAt, CreatedBy) VALUES ({unknownTicketId}, 'Unknown author', 'A legacy ticket that needs reconciliation.', 1, 0, {now}, {now}, 'unknown@example.test')");
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Tickets (Id, Title, Description, Priority, Status, CreatedAt, UpdatedAt, CreatedBy) VALUES ({identifierTicketId}, 'Legacy identifier', 'A legacy identifier is not assumed to be a subject.', 1, 0, {now}, {now}, 'legacy-id-42')");
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Tickets (Id, Title, Description, Priority, Status, CreatedAt, UpdatedAt, CreatedBy) VALUES ({blankTicketId}, 'Blank author', 'A blank legacy author remains unresolved.', 1, 0, {now}, {now}, '   ')");
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Comments (Id, TicketId, Text, CreatedAt, CreatedBy) VALUES ({knownCommentId}, {knownTicketId}, 'Known legacy comment', {now}, 'EXISTING@example.test')");
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Comments (Id, TicketId, Text, CreatedAt, CreatedBy) VALUES ({unknownCommentId}, {unknownTicketId}, 'Unknown legacy comment', {now}, 'unknown@example.test')");
            await db.Database.MigrateAsync();
            db.Users.Add(new User("subject-a", " Existing@Example.test ", "Existing User A", UserRole.Agent));
            db.Users.Add(new User("subject-b", "existing@example.test", "Existing User B", UserRole.Agent));
            await db.SaveChangesAsync();
        }

        await using (var db = new TicketsDbContext(options))
        {
            await DatabaseInitializer.InitializeAsync(db, initializeSchema: false, initializeData: true);
            var beforeSecondRun = await SnapshotAsync(db);

            await DatabaseInitializer.InitializeAsync(db, initializeSchema: false, initializeData: true);
            var afterSecondRun = await SnapshotAsync(db);

            Assert.Equal(beforeSecondRun, afterSecondRun);
            Assert.Equal(5, await db.Tickets.CountAsync());
            Assert.Equal(2, await db.Comments.CountAsync());
            Assert.Equal(2, await db.Users.CountAsync());
            Assert.Equal(0, await db.Tickets.CountAsync(ticket => ticket.CreatedByUserId != null));
            Assert.Equal(0, await db.Comments.CountAsync(comment => comment.CreatedByUserId != null));
            Assert.Equal(" Existing@Example.test ", (await db.Tickets.SingleAsync(ticket => ticket.Id == knownTicketId)).CreatedBy);
            Assert.Equal("existing@example.test", (await db.Tickets.SingleAsync(ticket => ticket.Id == repeatedCaseTicketId)).CreatedBy);
            Assert.Null((await db.Tickets.SingleAsync(ticket => ticket.Id == unknownTicketId)).CreatedByUserId);
            Assert.Null((await db.Tickets.SingleAsync(ticket => ticket.Id == identifierTicketId)).CreatedByUserId);
            Assert.Null((await db.Tickets.SingleAsync(ticket => ticket.Id == blankTicketId)).CreatedByUserId);
            Assert.Null((await db.Comments.SingleAsync(comment => comment.Id == unknownCommentId)).CreatedByUserId);
        }
    }

    [Fact]
    public async Task Skips_migrations_and_seed_when_initialization_is_disabled()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<TicketsDbContext>()
            .UseSqlite(connection)
            .Options;
        var now = DateTime.UtcNow;

        await using (var db = new TicketsDbContext(options))
        {
            await db.Database.MigrateAsync();
            db.Users.Add(new User("legacy-subject", "legacy@example.test", "Legacy User", UserRole.Agent));
            await db.SaveChangesAsync();
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO Tickets (Id, Title, Description, Priority, Status, CreatedAt, UpdatedAt, CreatedBy) VALUES ({Guid.NewGuid()}, 'Existing ticket', 'Existing data must remain unchanged.', 1, 0, {now}, {now}, 'legacy-subject')");
        }

        await using (var db = new TicketsDbContext(options))
        {
            await DatabaseInitializer.InitializeAsync(db, initializeSchema: false, initializeData: false);

            Assert.Equal(1, await db.Tickets.CountAsync());
            Assert.Equal(1, await db.Users.CountAsync());
            Assert.Equal(0, await db.Tickets.CountAsync(ticket => ticket.CreatedByUserId != null));
        }
    }

    private static async Task<string> SnapshotAsync(TicketsDbContext db)
        => string.Join("|", await db.Tickets.OrderBy(ticket => ticket.Id)
            .Select(ticket => $"{ticket.Id}:{ticket.CreatedBy}:{ticket.CreatedByUserId}")
            .ToListAsync());
}
