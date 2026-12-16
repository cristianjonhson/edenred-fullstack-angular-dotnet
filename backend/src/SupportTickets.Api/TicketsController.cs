using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SupportTickets.Application;
using SupportTickets.Domain;

namespace SupportTickets.Api;

[ApiController]
[Route(ApiConstants.TicketsRoute)]
[Authorize(Policy = AuthenticationSetup.TicketReaderPolicy)]
public sealed class TicketsController(ITicketService service) : ControllerBase
{
    /// <summary>Searches tickets using optional filters and server-side pagination.</summary>
    /// <response code="200">Returns the matching page.</response>
    /// <response code="400">The query parameters are invalid.</response>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<TicketResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<PagedResponse<TicketResponse>> Search(
        [FromQuery] TicketStatus? status,
        [FromQuery] TicketPriority? priority,
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => service.SearchAsync(status, priority, q, page, pageSize, ct);

    /// <summary>Returns a ticket by identifier.</summary>
    /// <response code="200">Returns the ticket.</response>
    /// <response code="404">The ticket does not exist.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<TicketResponse> Get(Guid id, CancellationToken ct)
        => service.GetAsync(id, ct);

    /// <summary>Creates a ticket for the authenticated current user.</summary>
    /// <response code="200">Returns the created ticket.</response>
    /// <response code="400">The request body is invalid.</response>
    [HttpPost]
    [Authorize(Policy = AuthenticationSetup.TicketWriterPolicy)]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public Task<TicketResponse> Create(CreateTicketRequest request, CancellationToken ct)
        => service.CreateAsync(request, User.ToAuthenticatedUser(), ct);

    /// <summary>Updates the editable fields of a ticket.</summary>
    /// <response code="200">Returns the updated ticket.</response>
    /// <response code="400">The request body is invalid.</response>
    /// <response code="404">The ticket does not exist.</response>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthenticationSetup.SupervisorPolicy)]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<TicketResponse> Update(Guid id, UpdateTicketRequest request, CancellationToken ct)
        => service.UpdateAsync(id, request, ct);

    /// <summary>Advances a ticket to the requested status.</summary>
    /// <response code="200">Returns the ticket with its new status.</response>
    /// <response code="400">The request body is invalid.</response>
    /// <response code="404">The ticket does not exist.</response>
    /// <response code="409">The status transition is not allowed.</response>
    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = AuthenticationSetup.SupervisorPolicy)]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public Task<TicketResponse> ChangeStatus(Guid id, ChangeStatusRequest request, CancellationToken ct)
        => service.ChangeStatusAsync(id, request, ct);

    /// <summary>Returns comments ordered by creation time.</summary>
    /// <response code="200">Returns the ticket comments.</response>
    /// <response code="404">The ticket does not exist.</response>
    [HttpGet("{id:guid}/comments")]
    [ProducesResponseType(typeof(IReadOnlyList<CommentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<IReadOnlyList<CommentResponse>> Comments(Guid id, CancellationToken ct)
        => service.GetCommentsAsync(id, ct);

    /// <summary>Adds a comment to a ticket for the authenticated current user.</summary>
    /// <response code="200">Returns the created comment.</response>
    /// <response code="400">The request body is invalid.</response>
    /// <response code="404">The ticket does not exist.</response>
    [HttpPost("{id:guid}/comments")]
    [Authorize(Policy = AuthenticationSetup.TicketWriterPolicy)]
    [ProducesResponseType(typeof(CommentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public Task<CommentResponse> AddComment(Guid id, CreateCommentRequest request, CancellationToken ct)
        => service.AddCommentAsync(id, request, User.ToAuthenticatedUser(), ct);
}
