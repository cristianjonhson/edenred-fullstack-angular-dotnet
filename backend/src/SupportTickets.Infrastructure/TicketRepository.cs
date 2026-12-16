using Microsoft.EntityFrameworkCore;
using SupportTickets.Application;
using SupportTickets.Domain;

namespace SupportTickets.Infrastructure;

public sealed class TicketRepository(TicketsDbContext db) : ITicketRepository
{
    public async Task<(IReadOnlyList<Ticket> Items, int Total)> SearchAsync(
        TicketStatus? status,
        TicketPriority? priority,
        string? query,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        var tickets = db.Tickets.AsNoTracking().AsQueryable();

        if (status is not null)
            tickets = tickets.Where(ticket => ticket.Status == status);
        if (priority is not null)
            tickets = tickets.Where(ticket => ticket.Priority == priority);
        if (!string.IsNullOrWhiteSpace(query))
            tickets = tickets.Where(ticket => ticket.Title.Contains(query) || ticket.Description.Contains(query));

        var total = await tickets.CountAsync(ct);
        var items = await tickets
            .OrderByDescending(ticket => ticket.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return (items, total);
    }

    public Task<Ticket?> GetAsync(Guid id, CancellationToken ct)
        => db.Tickets.FirstOrDefaultAsync(ticket => ticket.Id == id, ct);

    public Task AddAsync(Ticket ticket, CancellationToken ct)
        => db.Tickets.AddAsync(ticket, ct).AsTask();

    public Task SaveAsync(CancellationToken ct)
        => db.SaveChangesAsync(ct);

    public async Task<IReadOnlyList<Comment>> GetCommentsAsync(Guid ticketId, CancellationToken ct)
        => await db.Comments
            .AsNoTracking()
            .Where(comment => comment.TicketId == ticketId)
            .OrderBy(comment => comment.CreatedAt)
            .ToListAsync(ct);

    public Task AddCommentAsync(Comment comment, CancellationToken ct)
        => db.Comments.AddAsync(comment, ct).AsTask();

    public async Task<User> GetOrCreateUserAsync(AuthenticatedUser identity, CancellationToken ct)
    {
        var user = await db.Users.SingleOrDefaultAsync(item => item.Subject == identity.Subject, ct);
        if (user is not null)
            return user;

        user = new User(identity.Subject, identity.Email, identity.DisplayName, identity.Role);
        await db.Users.AddAsync(user, ct);
        return user;
    }
}
