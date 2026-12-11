using Helpdesk.Application.Dtos;
using Helpdesk.Application.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Helpdesk.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/tickets")]
[Produces("application/json")]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status401Unauthorized)]
[ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status500InternalServerError)]
public sealed class TicketsController : ControllerBase
{
    private readonly ITicketService _tickets;

    public TicketsController(ITicketService tickets)
    {
        _tickets = tickets;
    }

    /// <summary>
    /// Lista tickets con filtros, búsqueda, orden y paginación.
    /// </summary>
    /// <param name="query">Filtros: status, priority, q (texto), page, pageSize, sortBy y descending.</param>
    /// <param name="ct">Token de cancelación de la petición.</param>
    /// <response code="200">Página de tickets con el total de resultados.</response>
    /// <response code="400">Algún parámetro de la consulta no es válido.</response>
    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<TicketListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<PagedResult<TicketListItemDto>>> Search(
        [FromQuery] TicketQuery query, CancellationToken ct)
    {
        return Ok(await _tickets.SearchAsync(query, ct));
    }

    /// <summary>
    /// Obtiene el detalle de un ticket.
    /// </summary>
    /// <param name="id">Identificador del ticket.</param>
    /// <param name="ct">Token de cancelación de la petición.</param>
    /// <response code="200">Detalle del ticket, con los estados a los que puede pasar.</response>
    /// <response code="404">El ticket no existe.</response>
    [HttpGet("{id:long}")]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketDetailDto>> GetById(long id, CancellationToken ct)
    {
        return Ok(await _tickets.GetByIdAsync(id, ct));
    }

    /// <summary>
    /// Crea un ticket. Queda en estado Open y el creador es el usuario autenticado.
    /// </summary>
    /// <param name="request">Título, descripción y prioridad.</param>
    /// <param name="ct">Token de cancelación de la petición.</param>
    /// <response code="201">Ticket creado. El encabezado Location apunta a su detalle.</response>
    /// <response code="400">Los datos no cumplen las validaciones.</response>
    [HttpPost]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    public async Task<ActionResult<TicketDetailDto>> Create(
        [FromBody] CreateTicketRequest request, CancellationToken ct)
    {
        var created = await _tickets.CreateAsync(request, ct);
        return CreatedAtAction(nameof(GetById), new { id = created.Id }, created);
    }

    /// <summary>
    /// Actualiza título, descripción y prioridad de un ticket.
    /// </summary>
    /// <param name="id">Identificador del ticket.</param>
    /// <param name="request">Nuevos datos del ticket.</param>
    /// <param name="ct">Token de cancelación de la petición.</param>
    /// <response code="200">Ticket actualizado.</response>
    /// <response code="400">Los datos no cumplen las validaciones.</response>
    /// <response code="404">El ticket no existe.</response>
    /// <response code="409">El ticket está cerrado y no se puede modificar.</response>
    [HttpPut("{id:long}")]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketDetailDto>> Update(
        long id, [FromBody] UpdateTicketRequest request, CancellationToken ct)
    {
        return Ok(await _tickets.UpdateAsync(id, request, ct));
    }

    /// <summary>
    /// Cambia el estado de un ticket respetando el flujo permitido.
    /// </summary>
    /// <param name="id">Identificador del ticket.</param>
    /// <param name="request">Nuevo estado.</param>
    /// <param name="ct">Token de cancelación de la petición.</param>
    /// <response code="200">Estado actualizado.</response>
    /// <response code="400">El estado enviado no es válido.</response>
    /// <response code="404">El ticket no existe.</response>
    /// <response code="409">La transición de estado no está permitida.</response>
    [HttpPatch("{id:long}/status")]
    [ProducesResponseType(typeof(TicketDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketDetailDto>> ChangeStatus(
        long id, [FromBody] ChangeStatusRequest request, CancellationToken ct)
    {
        return Ok(await _tickets.ChangeStatusAsync(id, request, ct));
    }
}