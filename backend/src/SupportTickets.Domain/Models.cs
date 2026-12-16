namespace SupportTickets.Domain;

public enum TicketPriority
{
    Low,
    Medium,
    High,
    Critical
}

public enum TicketStatus
{
    Open,
    InProgress,
    Resolved,
    Closed
}

public enum UserRole
{
    Agent,
    Supervisor
}

public sealed class User
{
    private User()
    {
    }

    public User(string subject, string email, string displayName, UserRole role)
    {
        Id = Guid.NewGuid();
        Subject = subject;
        Email = email;
        DisplayName = displayName;
        Role = role;
    }

    public Guid Id { get; private set; }
    public string Subject { get; private set; } = null!;
    public string Email { get; private set; } = null!;
    public string DisplayName { get; private set; } = null!;
    public UserRole Role { get; private set; }
    public List<Ticket> CreatedTickets { get; private set; } = [];
    public List<Comment> CreatedComments { get; private set; } = [];
}

public sealed class Ticket
{
    private Ticket()
    {
    }

    public Ticket(string title, string description, TicketPriority priority, User createdBy)
    {
        Id = Guid.NewGuid();
        Title = title;
        Description = description;
        Priority = priority;
        Status = TicketStatus.Open;
        CreatedBy = createdBy.DisplayName;
        CreatedByUserId = createdBy.Id;
        CreatedByUser = createdBy;
        CreatedAt = DateTime.UtcNow;
        UpdatedAt = CreatedAt;
    }

    public Guid Id { get; private set; }
    public string Title { get; private set; } = null!;
    public string Description { get; private set; } = null!;
    public TicketPriority Priority { get; private set; }
    public TicketStatus Status { get; private set; }
    public DateTime CreatedAt { get; private set; }
    public DateTime UpdatedAt { get; private set; }
    public string CreatedBy { get; private set; } = null!;
    public Guid? CreatedByUserId { get; private set; }
    public User? CreatedByUser { get; private set; }
    public List<Comment> Comments { get; private set; } = [];

    public void Update(string title, string description, TicketPriority priority)
    {
        Title = title;
        Description = description;
        Priority = priority;
        UpdatedAt = DateTime.UtcNow;
    }

    public void LinkAuthor(User user)
    {
        CreatedByUser = user;
        CreatedByUserId = user.Id;
    }

    public void ChangeStatus(TicketStatus status)
    {
        if ((int)status != (int)Status + 1)
            throw new InvalidStatusTransitionException(Status, status);

        Status = status;
        UpdatedAt = DateTime.UtcNow;
    }
}

public sealed class Comment
{
    private Comment()
    {
    }

    public Comment(Guid ticketId, string text, User createdBy)
    {
        Id = Guid.NewGuid();
        TicketId = ticketId;
        Text = text;
        CreatedBy = createdBy.DisplayName;
        CreatedByUserId = createdBy.Id;
        CreatedByUser = createdBy;
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid TicketId { get; private set; }
    public string Text { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public string CreatedBy { get; private set; } = null!;
    public Guid? CreatedByUserId { get; private set; }
    public User? CreatedByUser { get; private set; }

    public void LinkAuthor(User user)
    {
        CreatedByUser = user;
        CreatedByUserId = user.Id;
    }
}

public sealed class InvalidStatusTransitionException(TicketStatus current, TicketStatus requested)
    : Exception($"La transición de estado de {current} a {requested} no está permitida.")
{
    public TicketStatus Current { get; } = current;
    public TicketStatus Requested { get; } = requested;
}
