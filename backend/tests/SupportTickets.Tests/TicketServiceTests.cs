using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using SupportTickets.Application;
using SupportTickets.Domain;
using Xunit;

namespace SupportTickets.Tests;

public sealed class TicketServiceTests
{
    private readonly Mock<ITicketRepository> repository = new();
    private readonly TicketService service;

    public TicketServiceTests()
    {
        service = new TicketService(repository.Object, NullLogger<TicketService>.Instance);
    }

    [Fact]
    public async Task Search_clamps_paging_and_trims_query()
    {
        repository
            .Setup(x => x.SearchAsync(null, null, "portal", 1, 100, It.IsAny<CancellationToken>()))
            .ReturnsAsync((Array.Empty<Ticket>(), 0));

        var result = await service.SearchAsync(null, null, " portal ", 0, 200, CancellationToken.None);

        Assert.Empty(result.Items);
        Assert.Equal(1, result.Page);
        Assert.Equal(100, result.PageSize);
        repository.VerifyAll();
    }

    [Fact]
    public async Task ChangeStatus_advances_ticket_and_saves()
    {
        var ticket = new Ticket("Valid title", "A sufficiently long description", TicketPriority.Low, TestUser());
        repository.Setup(x => x.GetAsync(ticket.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ticket);

        var result = await service.ChangeStatusAsync(
            ticket.Id,
            new ChangeStatusRequest { Status = TicketStatus.InProgress },
            CancellationToken.None);

        Assert.Equal(TicketStatus.InProgress, result.Status);
        repository.Verify(x => x.SaveAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task ChangeStatus_rejects_invalid_transition_without_saving()
    {
        var ticket = new Ticket("Valid title", "A sufficiently long description", TicketPriority.Low, TestUser());
        repository.Setup(x => x.GetAsync(ticket.Id, It.IsAny<CancellationToken>())).ReturnsAsync(ticket);

        await Assert.ThrowsAsync<InvalidStatusTransitionException>(() => service.ChangeStatusAsync(
            ticket.Id,
            new ChangeStatusRequest { Status = TicketStatus.Resolved },
            CancellationToken.None));

        repository.Verify(x => x.SaveAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Get_throws_not_found_when_repository_returns_null()
    {
        var id = Guid.NewGuid();
        repository.Setup(x => x.GetAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync((Ticket?)null);

        var exception = await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(id, CancellationToken.None));

        Assert.Contains(id.ToString(), exception.Message);
    }

    private static User TestUser() => new("test-user", "user@test", "Test User", UserRole.Agent);
}
