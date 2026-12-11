using FluentValidation;
using Helpdesk.Application.Abstractions;
using Helpdesk.Application.Dtos;
using Helpdesk.Application.Exceptions;
using Helpdesk.Application.Services;
using Helpdesk.Application.Validators;
using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Helpdesk.Domain.Exceptions;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Time.Testing;
using NSubstitute;
using Xunit;

namespace Helpdesk.Tests.Services;

public class TicketServiceTests
{
    private readonly ITicketRepository _tickets = Substitute.For<ITicketRepository>();
    private readonly IUnitOfWork _uow = Substitute.For<IUnitOfWork>();
    private readonly ICurrentUser _currentUser = Substitute.For<ICurrentUser>();
    private readonly FakeTimeProvider _clock = new(new DateTimeOffset(2026, 12, 1, 12, 0, 0, TimeSpan.Zero));
    private readonly TicketService _sut;

    public TicketServiceTests()
    {
        _currentUser.UserId.Returns(7L);

        _sut = new TicketService(
            _tickets,
            _uow,
            _currentUser,
            _clock,
            NullLogger<TicketService>.Instance,
            new TicketQueryValidator(),
            new CreateTicketRequestValidator(),
            new UpdateTicketRequestValidator(),
            new ChangeStatusRequestValidator());
    }

    private Ticket NewTicket() =>
        Ticket.Create("Título válido", "Descripción suficientemente larga", TicketPriority.Medium, 7,
            _clock.GetUtcNow().UtcDateTime);

    [Fact]
    public async Task Create_WithValidData_SavesTicketAndReturnsDetail()
    {
        var request = new CreateTicketRequest("  Error al iniciar sesión  ", "No puedo ingresar desde ayer", TicketPriority.High);
        var stored = Ticket.Create("Error al iniciar sesión", "No puedo ingresar desde ayer",
            TicketPriority.High, 7, _clock.GetUtcNow().UtcDateTime);
        _tickets.GetByIdAsync(Arg.Any<long>(), Arg.Any<CancellationToken>()).Returns(stored);

        var result = await _sut.CreateAsync(request, CancellationToken.None);

        Assert.Equal("Error al iniciar sesión", result.Title);
        Assert.Equal("Open", result.Status);
        await _tickets.Received(1).AddAsync(
            Arg.Is<Ticket>(t => t.Title == "Error al iniciar sesión" && t.CreatedBy == 7 && t.Status == TicketStatus.Open),
            Arg.Any<CancellationToken>());
        await _uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Create_WithShortTitle_ThrowsValidationAndDoesNotSave()
    {
        var request = new CreateTicketRequest("abc", "Descripción suficientemente larga", TicketPriority.Low);

        await Assert.ThrowsAsync<ValidationException>(() => _sut.CreateAsync(request, CancellationToken.None));

        await _tickets.DidNotReceive().AddAsync(Arg.Any<Ticket>(), Arg.Any<CancellationToken>());
        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task GetById_WhenTicketDoesNotExist_ThrowsNotFound()
    {
        _tickets.GetByIdAsync(99, Arg.Any<CancellationToken>()).Returns((Ticket?)null);

        await Assert.ThrowsAsync<NotFoundException>(() => _sut.GetByIdAsync(99, CancellationToken.None));
    }

    [Fact]
    public async Task ChangeStatus_WithValidStep_UpdatesStatusAndSaves()
    {
        var ticket = NewTicket();
        _tickets.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(ticket);

        var result = await _sut.ChangeStatusAsync(1, new ChangeStatusRequest(TicketStatus.InProgress), CancellationToken.None);

        Assert.Equal("InProgress", result.Status);
        Assert.Equal(_clock.GetUtcNow().UtcDateTime, result.UpdatedAt);
        Assert.Contains("Resolved", result.AllowedNextStatuses);
        await _uow.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ChangeStatus_SkippingSteps_ThrowsInvalidTransitionAndDoesNotSave()
    {
        var ticket = NewTicket();
        _tickets.GetByIdAsync(1, Arg.Any<CancellationToken>()).Returns(ticket);

        await Assert.ThrowsAsync<InvalidStatusTransitionException>(
            () => _sut.ChangeStatusAsync(1, new ChangeStatusRequest(TicketStatus.Closed), CancellationToken.None));

        await _uow.DidNotReceive().SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}