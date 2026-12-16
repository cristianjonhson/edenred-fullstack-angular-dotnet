using Microsoft.EntityFrameworkCore;
using SupportTickets.Domain;

namespace SupportTickets.Infrastructure;

public sealed class TicketsDbContext(DbContextOptions<TicketsDbContext> options) : DbContext(options)
{
    public DbSet<Ticket> Tickets => Set<Ticket>();
    public DbSet<Comment> Comments => Set<Comment>();
    public DbSet<User> Users => Set<User>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<Ticket>(entity =>
        {
            entity.HasKey(ticket => ticket.Id);
            entity.Property(ticket => ticket.Title).IsRequired().HasMaxLength(TicketConstraints.TitleMaximumLength);
            entity.Property(ticket => ticket.Description).IsRequired().HasMaxLength(TicketConstraints.DescriptionMaximumLength);
            entity.Property(ticket => ticket.CreatedBy).IsRequired().HasMaxLength(TicketConstraints.UserMaximumLength);
            entity.HasOne(ticket => ticket.CreatedByUser)
                .WithMany(user => user.CreatedTickets)
                .HasForeignKey(ticket => ticket.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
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
            entity.HasOne(comment => comment.CreatedByUser)
                .WithMany(user => user.CreatedComments)
                .HasForeignKey(comment => comment.CreatedByUserId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        model.Entity<User>(entity =>
        {
            entity.HasKey(user => user.Id);
            entity.HasIndex(user => user.Subject).IsUnique();
            entity.Property(user => user.Subject).IsRequired().HasMaxLength(200);
            entity.Property(user => user.Email).IsRequired().HasMaxLength(320);
            entity.Property(user => user.DisplayName).IsRequired().HasMaxLength(120);
            entity.Property(user => user.Role).HasConversion<string>().HasMaxLength(30);
        });
    }
}
