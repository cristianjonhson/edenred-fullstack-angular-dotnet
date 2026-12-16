using Microsoft.AspNetCore.Mvc;
using SupportTickets.Application;
using SupportTickets.Domain;

namespace SupportTickets.Api;

[ApiController]
[Route(ApiConstants.TicketsRoute)]
public sealed class TicketsController(ITicketService service) : ControllerBase
{
    [HttpGet]
    public Task<PagedResponse<TicketResponse>> Search(
        [FromQuery] TicketStatus? status,
        [FromQuery] TicketPriority? priority,
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => service.SearchAsync(status, priority, q, page, pageSize, ct);

    [HttpGet("{id:guid}")]
    public Task<TicketResponse> Get(Guid id, CancellationToken ct)
        => service.GetAsync(id, ct);

    [HttpPost]
    public Task<TicketResponse> Create(CreateTicketRequest request, CancellationToken ct)
        => service.CreateAsync(request, UserName(), ct);

    [HttpPut("{id:guid}")]
    public Task<TicketResponse> Update(Guid id, UpdateTicketRequest request, CancellationToken ct)
        => service.UpdateAsync(id, request, ct);

    [HttpPatch("{id:guid}/status")]
    public Task<TicketResponse> ChangeStatus(Guid id, ChangeStatusRequest request, CancellationToken ct)
        => service.ChangeStatusAsync(id, request, ct);

    [HttpGet("{id:guid}/comments")]
    public Task<IReadOnlyList<CommentResponse>> Comments(Guid id, CancellationToken ct)
        => service.GetCommentsAsync(id, ct);

    [HttpPost("{id:guid}/comments")]
    public Task<CommentResponse> AddComment(Guid id, CreateCommentRequest request, CancellationToken ct)
        => service.AddCommentAsync(id, request, UserName(), ct);

    private string UserName()
        => Request.Headers.TryGetValue(ApiConstants.UserHeader, out var user) && !string.IsNullOrWhiteSpace(user)
            ? user.ToString()
            : "anonymous@local";
}
