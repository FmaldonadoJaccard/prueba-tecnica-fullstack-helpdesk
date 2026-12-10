using FluentValidation;
using Helpdesk.Application.Abstractions;
using Helpdesk.Application.Dtos;
using Helpdesk.Application.Exceptions;
using Helpdesk.Application.Mapping;
using Helpdesk.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Helpdesk.Application.Services;

public interface ITicketService
{
    Task<PagedResult<TicketListItemDto>> SearchAsync(TicketQuery query, CancellationToken ct);
    Task<TicketDetailDto> GetByIdAsync(long id, CancellationToken ct);
    Task<TicketDetailDto> CreateAsync(CreateTicketRequest request, CancellationToken ct);
    Task<TicketDetailDto> UpdateAsync(long id, UpdateTicketRequest request, CancellationToken ct);
    Task<TicketDetailDto> ChangeStatusAsync(long id, ChangeStatusRequest request, CancellationToken ct);
}

public sealed class TicketService : ITicketService
{
    private readonly ITicketRepository _tickets;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _clock;
    private readonly ILogger<TicketService> _logger;
    private readonly IValidator<TicketQuery> _queryValidator;
    private readonly IValidator<CreateTicketRequest> _createValidator;
    private readonly IValidator<UpdateTicketRequest> _updateValidator;
    private readonly IValidator<ChangeStatusRequest> _statusValidator;

    public TicketService(
        ITicketRepository tickets,
        IUnitOfWork uow,
        ICurrentUser currentUser,
        TimeProvider clock,
        ILogger<TicketService> logger,
        IValidator<TicketQuery> queryValidator,
        IValidator<CreateTicketRequest> createValidator,
        IValidator<UpdateTicketRequest> updateValidator,
        IValidator<ChangeStatusRequest> statusValidator)
    {
        _tickets = tickets;
        _uow = uow;
        _currentUser = currentUser;
        _clock = clock;
        _logger = logger;
        _queryValidator = queryValidator;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
        _statusValidator = statusValidator;
    }

    public async Task<PagedResult<TicketListItemDto>> SearchAsync(TicketQuery query, CancellationToken ct)
    {
        var clean = query with { Q = query.Q?.Trim(), SortBy = query.SortBy?.Trim() ?? string.Empty };
        await _queryValidator.ValidateAndThrowAsync(clean, ct);
        return await _tickets.SearchAsync(clean, ct);
    }

    public async Task<TicketDetailDto> GetByIdAsync(long id, CancellationToken ct)
    {
        var ticket = await _tickets.GetByIdAsync(id, ct) ?? throw new NotFoundException("Ticket", id);
        return Mapper.ToDetail(ticket);
    }

    public async Task<TicketDetailDto> CreateAsync(CreateTicketRequest request, CancellationToken ct)
    {
        // Sanitización mínima: se recortan espacios antes de validar y guardar.
        var clean = request with { Title = request.Title?.Trim(), Description = request.Description?.Trim() };
        await _createValidator.ValidateAndThrowAsync(clean, ct);

        var ticket = Ticket.Create(
            clean.Title!, clean.Description!, clean.Priority, _currentUser.UserId, Now());

        await _tickets.AddAsync(ticket, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Ticket {TicketId} creado por el usuario {UserId} con prioridad {Priority}",
            ticket.Id, _currentUser.UserId, ticket.Priority);

        // Se vuelve a leer para incluir el nombre del creador en la respuesta.
        var created = await _tickets.GetByIdAsync(ticket.Id, ct) ?? throw new NotFoundException("Ticket", ticket.Id);
        return Mapper.ToDetail(created);
    }

    public async Task<TicketDetailDto> UpdateAsync(long id, UpdateTicketRequest request, CancellationToken ct)
    {
        var clean = request with { Title = request.Title?.Trim(), Description = request.Description?.Trim() };
        await _updateValidator.ValidateAndThrowAsync(clean, ct);

        var ticket = await _tickets.GetByIdAsync(id, ct) ?? throw new NotFoundException("Ticket", id);

        ticket.Update(clean.Title!, clean.Description!, clean.Priority, Now()); // puede lanzar DomainException (409)
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation("Ticket {TicketId} actualizado por el usuario {UserId}", id, _currentUser.UserId);
        return Mapper.ToDetail(ticket);
    }

    public async Task<TicketDetailDto> ChangeStatusAsync(long id, ChangeStatusRequest request, CancellationToken ct)
    {
        await _statusValidator.ValidateAndThrowAsync(request, ct);

        var ticket = await _tickets.GetByIdAsync(id, ct) ?? throw new NotFoundException("Ticket", id);
        var previous = ticket.Status;

        ticket.ChangeStatus(request.Status, Now()); // puede lanzar InvalidStatusTransitionException (409)
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Ticket {TicketId}: estado {From} -> {To} por el usuario {UserId}",
            id, previous, ticket.Status, _currentUser.UserId);
        return Mapper.ToDetail(ticket);
    }

    private DateTime Now() => _clock.GetUtcNow().UtcDateTime;
}