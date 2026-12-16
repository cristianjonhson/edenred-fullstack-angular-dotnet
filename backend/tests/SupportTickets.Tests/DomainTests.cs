using SupportTickets.Domain;
using Xunit;

namespace SupportTickets.Tests;

public sealed class DomainTests
{
    [Fact]
    public void Status_must_follow_the_defined_sequence()
    {
        var ticket = new Ticket("Valid title", "A sufficiently long description", TicketPriority.Low, "user@test");

        ticket.ChangeStatus(TicketStatus.InProgress);
        ticket.ChangeStatus(TicketStatus.Resolved);
        ticket.ChangeStatus(TicketStatus.Closed);

        Assert.Equal(TicketStatus.Closed, ticket.Status);
    }

    [Fact]
    public void Invalid_transition_throws_conflict_exception()
    {
        var ticket = new Ticket("Valid title", "A sufficiently long description", TicketPriority.Low, "user@test");

        Assert.Throws<InvalidStatusTransitionException>(() => ticket.ChangeStatus(TicketStatus.Resolved));
    }
}
