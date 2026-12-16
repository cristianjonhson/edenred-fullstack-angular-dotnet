using Microsoft.Extensions.Logging;
using SupportTickets.Domain;

namespace SupportTickets.Application;

public sealed class TicketService(ITicketRepository repository, ILogger<TicketService> logger) : ITicketService
{
    public async Task<PagedResponse<TicketResponse>> SearchAsync(
        TicketStatus? status,
        TicketPriority? priority,
        string? query,
        int page,
        int pageSize,
        CancellationToken ct)
    {
        page = Math.Max(1, page);
        pageSize = Math.Clamp(pageSize, 1, 100);

        var result = await repository.SearchAsync(status, priority, query?.Trim(), page, pageSize, ct);
        return new(result.Items.Select(Map).ToList(), page, pageSize, result.Total);
    }

    public async Task<TicketResponse> GetAsync(Guid id, CancellationToken ct)
        => Map(await Required(id, ct));

    public async Task<TicketResponse> CreateAsync(
        CreateTicketRequest request,
        AuthenticatedUser identity,
        CancellationToken ct)
    {
        var user = await repository.GetOrCreateUserAsync(identity, ct);
        var ticket = new Ticket(request.Title.Trim(), request.Description.Trim(), request.Priority, user);
        await repository.AddAsync(ticket, ct);
        await repository.SaveAsync(ct);
        logger.LogInformation("Created ticket {TicketId} by subject {Subject}", ticket.Id, identity.Subject);
        return Map(ticket);
    }

    public async Task<TicketResponse> UpdateAsync(
        Guid id,
        UpdateTicketRequest request,
        CancellationToken ct)
    {
        var ticket = await Required(id, ct);
        ticket.Update(request.Title.Trim(), request.Description.Trim(), request.Priority);
        await repository.SaveAsync(ct);
        return Map(ticket);
    }

    public async Task<TicketResponse> ChangeStatusAsync(
        Guid id,
        ChangeStatusRequest request,
        CancellationToken ct)
    {
        var ticket = await Required(id, ct);
        ticket.ChangeStatus(request.Status);
        await repository.SaveAsync(ct);
        logger.LogInformation("Changed ticket {TicketId} status to {Status}", id, request.Status);
        return Map(ticket);
    }

    public async Task<CommentResponse> AddCommentAsync(
        Guid id,
        CreateCommentRequest request,
        AuthenticatedUser identity,
        CancellationToken ct)
    {
        _ = await Required(id, ct);
        var user = await repository.GetOrCreateUserAsync(identity, ct);
        var comment = new Comment(id, request.Text.Trim(), user);
        await repository.AddCommentAsync(comment, ct);
        await repository.SaveAsync(ct);
        return Map(comment);
    }

    public async Task<IReadOnlyList<CommentResponse>> GetCommentsAsync(Guid id, CancellationToken ct)
    {
        _ = await Required(id, ct);
        return (await repository.GetCommentsAsync(id, ct)).Select(Map).ToList();
    }

    private async Task<Ticket> Required(Guid id, CancellationToken ct)
        => await repository.GetAsync(id, ct) ?? throw new NotFoundException("Ticket", id);

    private static TicketResponse Map(Ticket ticket)
        => new(ticket.Id, ticket.Title, ticket.Description, ticket.Priority, ticket.Status,
            AsUtc(ticket.CreatedAt), AsUtc(ticket.UpdatedAt), ticket.CreatedBy, ticket.CreatedByUserId);

    private static CommentResponse Map(Comment comment)
        => new(comment.Id, comment.TicketId, comment.Text, AsUtc(comment.CreatedAt), comment.CreatedBy,
            comment.CreatedByUserId);

    private static DateTime AsUtc(DateTime value)
        => DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
