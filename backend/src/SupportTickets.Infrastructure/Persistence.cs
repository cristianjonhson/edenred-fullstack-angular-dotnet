using Microsoft.EntityFrameworkCore;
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
