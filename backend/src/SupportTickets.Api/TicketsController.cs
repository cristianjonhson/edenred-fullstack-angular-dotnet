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
    /// <summary>Busca tickets con filtros opcionales y paginación del servidor.</summary>
    /// <response code="200">Devuelve la página coincidente.</response>
    /// <response code="400">Los parámetros de consulta no son válidos.</response>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResponse<TicketResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public Task<PagedResponse<TicketResponse>> Search(
        [FromQuery] TicketStatus? status,
        [FromQuery] TicketPriority? priority,
        [FromQuery] string? q,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
        => service.SearchAsync(status, priority, q, page, pageSize, ct);

    /// <summary>Devuelve un ticket por su identificador.</summary>
    /// <response code="200">Devuelve el ticket.</response>
    /// <response code="404">El ticket no existe.</response>
    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public Task<TicketResponse> Get(Guid id, CancellationToken ct)
        => service.GetAsync(id, ct);

    /// <summary>Crea un ticket para el usuario autenticado actual.</summary>
    /// <response code="200">Devuelve el ticket creado.</response>
    /// <response code="400">El cuerpo de la solicitud no es válido.</response>
    [HttpPost]
    [Authorize(Policy = AuthenticationSetup.TicketWriterPolicy)]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public Task<TicketResponse> Create(CreateTicketRequest request, CancellationToken ct)
        => service.CreateAsync(request, User.ToAuthenticatedUser(), ct);

    /// <summary>Actualiza los campos editables de un ticket.</summary>
    /// <response code="200">Devuelve el ticket actualizado.</response>
    /// <response code="400">El cuerpo de la solicitud no es válido.</response>
    /// <response code="404">El ticket no existe.</response>
    [HttpPut("{id:guid}")]
    [Authorize(Policy = AuthenticationSetup.SupervisorPolicy)]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public Task<TicketResponse> Update(Guid id, UpdateTicketRequest request, CancellationToken ct)
        => service.UpdateAsync(id, request, ct);

    /// <summary>Avanza un ticket al estado solicitado.</summary>
    /// <response code="200">Devuelve el ticket con su nuevo estado.</response>
    /// <response code="400">El cuerpo de la solicitud no es válido.</response>
    /// <response code="404">El ticket no existe.</response>
    /// <response code="409">La transición de estado no está permitida.</response>
    [HttpPatch("{id:guid}/status")]
    [Authorize(Policy = AuthenticationSetup.SupervisorPolicy)]
    [ProducesResponseType(typeof(TicketResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public Task<TicketResponse> ChangeStatus(Guid id, ChangeStatusRequest request, CancellationToken ct)
        => service.ChangeStatusAsync(id, request, ct);

    /// <summary>Devuelve los comentarios ordenados por fecha de creación.</summary>
    /// <response code="200">Devuelve los comentarios del ticket.</response>
    /// <response code="404">El ticket no existe.</response>
    [HttpGet("{id:guid}/comments")]
    [ProducesResponseType(typeof(IReadOnlyList<CommentResponse>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public Task<IReadOnlyList<CommentResponse>> Comments(Guid id, CancellationToken ct)
        => service.GetCommentsAsync(id, ct);

    /// <summary>Agrega un comentario al ticket para el usuario autenticado actual.</summary>
    /// <response code="200">Devuelve el comentario creado.</response>
    /// <response code="400">El cuerpo de la solicitud no es válido.</response>
    /// <response code="404">El ticket no existe.</response>
    [HttpPost("{id:guid}/comments")]
    [Authorize(Policy = AuthenticationSetup.TicketWriterPolicy)]
    [ProducesResponseType(typeof(CommentResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
    public Task<CommentResponse> AddComment(Guid id, CreateCommentRequest request, CancellationToken ct)
        => service.AddCommentAsync(id, request, User.ToAuthenticatedUser(), ct);
}
