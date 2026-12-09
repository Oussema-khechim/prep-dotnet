using Microsoft.Extensions.Logging.Abstractions;
using TicketDesk.Api.Dtos;
using TicketDesk.Api.Exceptions;
using TicketDesk.Api.Models;
using TicketDesk.Api.Repositories;
using TicketDesk.Api.Services;

namespace TicketDesk.Tests;

// xUnit ≈ JUnit 5. Une nouvelle instance de la classe est créée pour CHAQUE test :
// le constructeur joue le rôle de @BeforeEach.
public class TicketServiceTests
{
    private readonly TicketService _service;

    public TicketServiceTests()
    {
        // Vrai repository en mémoire (pas de mock). Pour mocker : paquet Moq ou NSubstitute (≈ Mockito).
        _service = new TicketService(new InMemoryTicketRepository(), NullLogger<TicketService>.Instance);
    }

    [Fact]   // ≈ @Test
    public async Task Create_sets_status_open_and_trims_title()
    {
        var t = await _service.CreateAsync(new CreateTicketRequest("  Imprimante HS  ", null, Priority.High));

        Assert.Equal("Imprimante HS", t.Title);
        Assert.Equal("Open", t.Status);
        Assert.True(t.Id > 0);
    }

    [Fact]
    public async Task Assign_moves_open_ticket_to_in_progress()
    {
        var t = await _service.CreateAsync(new CreateTicketRequest("VPN", null));

        var assigned = await _service.AssignAsync(t.Id, "alice");

        Assert.Equal("alice", assigned.AssignedTo);
        Assert.Equal("InProgress", assigned.Status);
    }

    [Fact]
    public async Task Resolve_without_assignee_is_rejected()
    {
        var t = await _service.CreateAsync(new CreateTicketRequest("Wifi", null));
        await _service.ChangeStatusAsync(t.Id, TicketStatus.InProgress);

        // ≈ assertThrows(BusinessRuleException.class, () -> ...)
        await Assert.ThrowsAsync<BusinessRuleException>(
            () => _service.ChangeStatusAsync(t.Id, TicketStatus.Resolved));
    }

    [Theory]   // ≈ @ParameterizedTest
    [InlineData(TicketStatus.Resolved)]   // ≈ @ValueSource / @CsvSource
    [InlineData(TicketStatus.Closed)]
    public async Task Open_ticket_cannot_jump_ahead(TicketStatus target)
    {
        var t = await _service.CreateAsync(new CreateTicketRequest("Écran", null));

        await Assert.ThrowsAsync<BusinessRuleException>(() => _service.ChangeStatusAsync(t.Id, target));
    }

    [Fact]
    public async Task Get_unknown_id_throws_not_found()
    {
        await Assert.ThrowsAsync<NotFoundException>(() => _service.GetAsync(999));
    }

    [Fact]
    public async Task Stats_group_tickets_by_status()
    {
        var a = await _service.CreateAsync(new CreateTicketRequest("A", null));
        await _service.CreateAsync(new CreateTicketRequest("B", null));
        await _service.AssignAsync(a.Id, "bob");

        var stats = await _service.GetStatsAsync();

        Assert.Equal(2, stats.Total);
        Assert.Equal(1, stats.ByStatus["Open"]);
        Assert.Equal(1, stats.ByStatus["InProgress"]);
    }
}
