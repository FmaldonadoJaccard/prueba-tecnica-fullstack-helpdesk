using Helpdesk.Domain.Entities;
using Helpdesk.Domain.Enums;
using Helpdesk.Domain.Exceptions;
using Helpdesk.Domain.Rules;

namespace Helpdesk.Tests.Domain;

public class TicketTests
{
    private static readonly DateTime Now = new(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);

    private static Ticket NewTicket() =>
        Ticket.Create("Falla en facturación", "No carga el módulo de facturación", TicketPriority.High, 1, Now);

    [Fact]
    public void Create_StartsOpen()
    {
        var ticket = NewTicket();

        Assert.Equal(TicketStatus.Open, ticket.Status);
        Assert.Equal(Now, ticket.CreatedAt);
        Assert.Null(ticket.UpdatedAt);
    }

    [Theory]
    [InlineData(TicketStatus.Open, TicketStatus.InProgress)]
    [InlineData(TicketStatus.InProgress, TicketStatus.Resolved)]
    [InlineData(TicketStatus.Resolved, TicketStatus.Closed)]
    public void CanTransition_ForwardOneStep_IsAllowed(TicketStatus from, TicketStatus to) =>
        Assert.True(TicketStatusRules.CanTransition(from, to));

    [Theory]
    [InlineData(TicketStatus.InProgress, TicketStatus.Open)]
    [InlineData(TicketStatus.Resolved, TicketStatus.InProgress)]
    public void CanTransition_BackwardOneStep_IsAllowed(TicketStatus from, TicketStatus to) =>
        Assert.True(TicketStatusRules.CanTransition(from, to));

    [Theory]
    [InlineData(TicketStatus.Open, TicketStatus.Resolved)]
    [InlineData(TicketStatus.Open, TicketStatus.Closed)]
    [InlineData(TicketStatus.InProgress, TicketStatus.Closed)]
    [InlineData(TicketStatus.Resolved, TicketStatus.Open)]
    [InlineData(TicketStatus.Closed, TicketStatus.Resolved)]
    [InlineData(TicketStatus.Closed, TicketStatus.InProgress)]
    [InlineData(TicketStatus.Closed, TicketStatus.Open)]
    [InlineData(TicketStatus.Open, TicketStatus.Open)]
    [InlineData(TicketStatus.Closed, TicketStatus.Closed)]
    public void CanTransition_SkippingStatesOrSameStatus_IsRejected(TicketStatus from, TicketStatus to) =>
        Assert.False(TicketStatusRules.CanTransition(from, to));

    [Fact]
    public void ChangeStatus_ValidTransition_UpdatesStatusAndTimestamp()
    {
        var ticket = NewTicket();
        var later = Now.AddHours(1);

        ticket.ChangeStatus(TicketStatus.InProgress, later);

        Assert.Equal(TicketStatus.InProgress, ticket.Status);
        Assert.Equal(later, ticket.UpdatedAt);
    }

    [Fact]
    public void ChangeStatus_InvalidTransition_Throws()
    {
        var ticket = NewTicket();

        var ex = Assert.Throws<InvalidStatusTransitionException>(
            () => ticket.ChangeStatus(TicketStatus.Closed, Now));

        Assert.Equal(TicketStatus.Open, ex.From);
        Assert.Equal(TicketStatus.Closed, ex.To);
        Assert.Equal(TicketStatus.Open, ticket.Status);
    }

    [Fact]
    public void Update_ClosedTicket_Throws()
    {
        var ticket = NewTicket();
        ticket.ChangeStatus(TicketStatus.InProgress, Now);
        ticket.ChangeStatus(TicketStatus.Resolved, Now);
        ticket.ChangeStatus(TicketStatus.Closed, Now);

        Assert.Throws<DomainException>(
            () => ticket.Update("Nuevo título", "Nueva descripción larga", TicketPriority.Low, Now));
    }
}
