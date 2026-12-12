using Helpdesk.Application.Dtos;
using Helpdesk.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Helpdesk.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tickets/{ticketId:long}/comments")]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public sealed class CommentsController : ControllerBase
{
    private readonly ICommentService _comments;

    public CommentsController(ICommentService comments)
    {
        _comments = comments;
    }

    /// <summary>
    /// Lista los comentarios de un ticket, del más antiguo al más reciente.
    /// </summary>
    /// <param name="ticketId">Identificador del ticket.</param>
    /// <param name="ct">Token de cancelación de la petición.</param>
    /// <response code="200">Lista de comentarios (puede estar vacía).</response>
    /// <response code="404">El ticket no existe.</response>
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<CommentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<IReadOnlyList<CommentDto>>> GetByTicket(long ticketId, CancellationToken ct)
    {
        return Ok(await _comments.GetByTicketAsync(ticketId, ct));
    }

    /// <summary>
    /// Agrega un comentario a un ticket. El autor es el usuario autenticado.
    /// </summary>
    /// <param name="ticketId">Identificador del ticket.</param>
    /// <param name="request">Texto del comentario.</param>
    /// <param name="ct">Token de cancelación de la petición.</param>
    /// <response code="201">Comentario creado.</response>
    /// <response code="400">El texto no cumple las validaciones.</response>
    /// <response code="404">El ticket no existe.</response>
    [HttpPost]
    [ProducesResponseType(typeof(CommentDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<CommentDto>> Create(
        long ticketId, [FromBody] CreateCommentRequest request, CancellationToken ct)
    {
        var created = await _comments.CreateAsync(ticketId, request, ct);
        return CreatedAtAction(nameof(GetByTicket), new { ticketId }, created);
    }
}