using System.ComponentModel.DataAnnotations;
using SupportTickets.Domain;

namespace SupportTickets.Application;

public sealed class CreateTicketRequest
{
    [Required, StringLength(TicketConstraints.TitleMaximumLength, MinimumLength = TicketConstraints.TitleMinimumLength)]
    public string Title { get => title; init => title = value?.Trim()!; }

    [Required, StringLength(TicketConstraints.DescriptionMaximumLength, MinimumLength = TicketConstraints.DescriptionMinimumLength)]
    public string Description { get => description; init => description = value?.Trim()!; }

    [EnumDataType(typeof(TicketPriority))]
    public TicketPriority Priority { get; init; }

    private string title = null!;
    private string description = null!;
}

public sealed class UpdateTicketRequest
{
    [Required, StringLength(TicketConstraints.TitleMaximumLength, MinimumLength = TicketConstraints.TitleMinimumLength)]
    public string Title { get => title; init => title = value?.Trim()!; }

    [Required, StringLength(TicketConstraints.DescriptionMaximumLength, MinimumLength = TicketConstraints.DescriptionMinimumLength)]
    public string Description { get => description; init => description = value?.Trim()!; }

    [EnumDataType(typeof(TicketPriority))]
    public TicketPriority Priority { get; init; }

    private string title = null!;
    private string description = null!;
}

public sealed class ChangeStatusRequest
{
    [EnumDataType(typeof(TicketStatus))]
    public TicketStatus Status { get; init; }
}

public sealed class CreateCommentRequest
{
    [Required, StringLength(TicketConstraints.CommentMaximumLength, MinimumLength = TicketConstraints.CommentMinimumLength)]
    public string Text { get => text; init => text = value?.Trim()!; }

    private string text = null!;
}

public sealed record TicketResponse(
    Guid Id,
    string Title,
    string Description,
    TicketPriority Priority,
    TicketStatus Status,
    DateTime CreatedAt,
    DateTime UpdatedAt,
    string CreatedBy,
    Guid? CreatedByUserId);

public sealed record CommentResponse(
    Guid Id,
    Guid TicketId,
    string Text,
    DateTime CreatedAt,
    string CreatedBy,
    Guid? CreatedByUserId);

public sealed record AuthenticatedUser(
    string Subject,
    string Email,
    string DisplayName,
    UserRole Role);

public sealed record PagedResponse<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalItems);

public interface ITicketRepository
{
    Task<(IReadOnlyList<Ticket> Items, int Total)> SearchAsync(
        TicketStatus? status,
        TicketPriority? priority,
        string? query,
        int page,
        int pageSize,
        CancellationToken ct);

    Task<Ticket?> GetAsync(Guid id, CancellationToken ct);
    Task AddAsync(Ticket ticket, CancellationToken ct);
    Task SaveAsync(CancellationToken ct);
    Task<IReadOnlyList<Comment>> GetCommentsAsync(Guid ticketId, CancellationToken ct);
    Task AddCommentAsync(Comment comment, CancellationToken ct);
    Task<User> GetOrCreateUserAsync(AuthenticatedUser identity, CancellationToken ct);
}

public interface ITicketService
{
    Task<PagedResponse<TicketResponse>> SearchAsync(
        TicketStatus? status,
        TicketPriority? priority,
        string? query,
        int page,
        int pageSize,
        CancellationToken ct);

    Task<TicketResponse> GetAsync(Guid id, CancellationToken ct);
    Task<TicketResponse> CreateAsync(CreateTicketRequest request, AuthenticatedUser identity, CancellationToken ct);
    Task<TicketResponse> UpdateAsync(Guid id, UpdateTicketRequest request, CancellationToken ct);
    Task<TicketResponse> ChangeStatusAsync(Guid id, ChangeStatusRequest request, CancellationToken ct);
    Task<CommentResponse> AddCommentAsync(Guid id, CreateCommentRequest request, AuthenticatedUser identity, CancellationToken ct);
    Task<IReadOnlyList<CommentResponse>> GetCommentsAsync(Guid id, CancellationToken ct);
}
