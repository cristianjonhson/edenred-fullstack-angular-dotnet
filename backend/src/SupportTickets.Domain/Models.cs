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

public sealed class Ticket
{
    private Ticket()
    {
    }

    public Ticket(string title, string description, TicketPriority priority, string createdBy)
    {
        Id = Guid.NewGuid();
        Title = title;
        Description = description;
        Priority = priority;
        Status = TicketStatus.Open;
        CreatedBy = createdBy;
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
    public List<Comment> Comments { get; private set; } = [];

    public void Update(string title, string description, TicketPriority priority)
    {
        Title = title;
        Description = description;
        Priority = priority;
        UpdatedAt = DateTime.UtcNow;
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

    public Comment(Guid ticketId, string text, string createdBy)
    {
        Id = Guid.NewGuid();
        TicketId = ticketId;
        Text = text;
        CreatedBy = createdBy;
        CreatedAt = DateTime.UtcNow;
    }

    public Guid Id { get; private set; }
    public Guid TicketId { get; private set; }
    public string Text { get; private set; } = null!;
    public DateTime CreatedAt { get; private set; }
    public string CreatedBy { get; private set; } = null!;
}

public sealed class InvalidStatusTransitionException(TicketStatus current, TicketStatus requested)
    : Exception($"Invalid status transition from {current} to {requested}.")
{
    public TicketStatus Current { get; } = current;
    public TicketStatus Requested { get; } = requested;
}
