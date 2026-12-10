using FluentValidation;
using Helpdesk.Application.Abstractions;
using Helpdesk.Application.Dtos;
using Helpdesk.Application.Exceptions;
using Helpdesk.Application.Mapping;
using Helpdesk.Domain.Entities;
using Microsoft.Extensions.Logging;

namespace Helpdesk.Application.Services;

public interface ICommentService
{
    Task<IReadOnlyList<CommentDto>> GetByTicketAsync(long ticketId, CancellationToken ct);
    Task<CommentDto> CreateAsync(long ticketId, CreateCommentRequest request, CancellationToken ct);
}

public sealed class CommentService : ICommentService
{
    private readonly ITicketRepository _tickets;
    private readonly ICommentRepository _comments;
    private readonly IUserRepository _users;
    private readonly IUnitOfWork _uow;
    private readonly ICurrentUser _currentUser;
    private readonly TimeProvider _clock;
    private readonly ILogger<CommentService> _logger;
    private readonly IValidator<CreateCommentRequest> _validator;

    public CommentService(
        ITicketRepository tickets,
        ICommentRepository comments,
        IUserRepository users,
        IUnitOfWork uow,
        ICurrentUser currentUser,
        TimeProvider clock,
        ILogger<CommentService> logger,
        IValidator<CreateCommentRequest> validator)
    {
        _tickets = tickets;
        _comments = comments;
        _users = users;
        _uow = uow;
        _currentUser = currentUser;
        _clock = clock;
        _logger = logger;
        _validator = validator;
    }

    public async Task<IReadOnlyList<CommentDto>> GetByTicketAsync(long ticketId, CancellationToken ct)
    {
        if (!await _tickets.ExistsAsync(ticketId, ct))
        {
            throw new NotFoundException("Ticket", ticketId);
        }

        var comments = await _comments.GetByTicketAsync(ticketId, ct);
        return comments
            .Select(c => Mapper.ToDto(c, c.CreatedByUser?.DisplayName ?? string.Empty))
            .ToList();
    }

    public async Task<CommentDto> CreateAsync(long ticketId, CreateCommentRequest request, CancellationToken ct)
    {
        var clean = request with { Text = request.Text?.Trim() };
        await _validator.ValidateAndThrowAsync(clean, ct);

        if (!await _tickets.ExistsAsync(ticketId, ct))
        {
            throw new NotFoundException("Ticket", ticketId);
        }

        var comment = Comment.Create(ticketId, clean.Text!, _currentUser.UserId, _clock.GetUtcNow().UtcDateTime);
        await _comments.AddAsync(comment, ct);
        await _uow.SaveChangesAsync(ct);

        _logger.LogInformation(
            "Comentario {CommentId} agregado al ticket {TicketId} por el usuario {UserId}",
            comment.Id, ticketId, _currentUser.UserId);

        var author = await _users.GetByIdAsync(_currentUser.UserId, ct);
        return Mapper.ToDto(comment, author?.DisplayName ?? string.Empty);
    }
}