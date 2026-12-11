using FluentValidation;
using Helpdesk.Application.Abstractions;
using Helpdesk.Application.Dtos;
using Helpdesk.Application.Exceptions;
using Helpdesk.Application.Services;
using Helpdesk.Application.Validators;
using Helpdesk.Domain.Entities;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Xunit;

namespace Helpdesk.Tests.Services;

public class CommentServiceTests
{
    private readonly ITicketRepository _tickets = Substitute.For<ITicketRepository>();
    private readonly ICommentRepository _comments = Substitute.For<ICommentRepository>();
    private readonly IUserRepository _users = Substitute.For<IUserRepository>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly FakeTimeProvider _clock = new();
    private readonly CommentService _sut;

    public CommentServiceTests()
    {
        _currentUser.UserId.Returns(7L);

        _sut = new CommentService(
            _tickets,
            _comments,
            _users,
            _uow,
            _currentUser,
            _clock,
            NullLogger<CommentService>.Instance,
            new CreateCommentRequestValidator());
    }

    [Fact]
    public async Task Create_WithValidText_SavesCommentWithAuthorFromCurrentUser()
    {
        var author = new User("felipe.maldonado@empresa.cl", "Felipe Maldonado", "hash", DateTime.UtcNow);
        _tickets.ExistsAsync(5, Arg.Any<CancellationToken>()).Returns(true);
        _users.GetByIdAsync(7, Arg.Any<CancellationToken>()).Returns(author);

        var result = await _sut.CreateAsync(
            5, new CreateCommentRequest("  Estoy revisando el caso  "), CancellationToken.None);

        Assert.Equal("Estoy revisando el caso", result.Text);
        Assert.Equal(5, result.TicketId);
        Assert.Equal(7, result.CreatedBy);
        Assert.Equal("Felipe Maldonado", result.CreatedByName);
        await _comments.Received(1).AddAsync(
            Arg.Is<Comment>(c => c.TicketId == 5 && c.CreatedBy == 7 && c.Text == "Estoy revisando el caso"),
            Arg.Any<CancellationToken>());
        await _uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_WhenTicketDoesNotExist_ThrowsNotFoundAndDoesNotSave()
    {
        _tickets.ExistsAsync(99, Arg.Any<CancellationToken>()).Returns(false);

        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.CreateAsync(99, new CreateCommentRequest("Comentario válido"), CancellationToken.None));

        await _comments.DidNotReceive().AddAsync(Arg.Any<Comment>(), Arg.Any<CancellationToken>());
        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_WithTooShortText_ThrowsValidationBeforeCheckingTicket()
    {
        await Assert.ThrowsAsync<ValidationException>(
            () => _sut.CreateAsync(5, new CreateCommentRequest("a"), CancellationToken.None));

        await _tickets.DidNotReceive().ExistsAsync(Arg.Any<long>(), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetByTicket_WhenTicketDoesNotExist_ThrowsNotFound()
    {
        _tickets.ExistsAsync(99, Arg.Any<CancellationToken>()).Returns(false);

        await Assert.ThrowsAsync<NotFoundException>(
            () => _sut.GetByTicketAsync(99, CancellationToken.None));
    }

    [Fact]
    public async Task GetByTicket_ReturnsCommentsInTheSameOrder()
    {
        var now = _clock.GetUtcNow().UtcDateTime;
        IReadOnlyList<Comment> stored = new List<Comment>
        {
            Comment.Create(5, "Primer comentario", 7, now),
            Comment.Create(5, "Segundo comentario", 8, now)
        };
        _tickets.ExistsAsync(5, Arg.Any<CancellationToken>()).Returns(true);
        _comments.GetByTicketAsync(5, Arg.Any<CancellationToken>()).Returns(stored);

        var result = await _sut.GetByTicketAsync(5, CancellationToken.None);

        Assert.Equal(2, result.Count);
        Assert.Equal("Primer comentario", result[0].Text);
        Assert.Equal("Segundo comentario", result[1].Text);
    }
}