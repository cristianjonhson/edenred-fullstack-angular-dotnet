using Microsoft.EntityFrameworkCore;
using SupportTickets.Application;
using SupportTickets.Domain;

namespace SupportTickets.Infrastructure;

public sealed class TicketsDbContext(DbContextOptions<TicketsDbContext> options) : DbContext(options)
{
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Comment> Comments => Set<Comment>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Ticket>(entity =>
        {
            entity.HasKey(ticket => ticket.Id);
            entity.Property(ticket => ticket.Title).IsRequired().HasMaxLength(TicketConstraints.TitleMaximumLength);
            entity.Property(ticket => ticket.Description).IsRequired().HasMaxLength(TicketConstraints.DescriptionMaximumLength);
            entity.Property(ticket => ticket.CreatedBy).IsRequired().HasMaxLength(TicketConstraints.UserMaximumLength);
            entity.HasMany(ticket => ticket.Comments)
                .WithOne()
                .HasForeignKey(comment => comment.TicketId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        model.Entity<Comment>(entity =>
        {
            entity.HasKey(comment => comment.Id);
            entity.Property(comment => comment.Text).IsRequired().HasMaxLength(TicketConstraints.CommentMaximumLength);
            entity.Property(comment => comment.CreatedBy).IsRequired().HasMaxLength(TicketConstraints.UserMaximumLength);
        });
    }
}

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
}

public static class SeedData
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
