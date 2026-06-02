using EventTicketHub.Domain.Entities;
using EventTicketHub.Domain.Enums;
using FluentAssertions;

namespace EventTicketHub.Domain.Tests.Entities;

public class EventSeatTests
{
    [Fact]
    public void Create_WithValidData_SetsPropertiesAndAvailableStatus()
    {
        var now = DateTime.UtcNow;
        var eventId = Guid.NewGuid();
        var seatId = Guid.NewGuid();

        var eventSeat = EventSeat.Create(eventId, seatId, 99.99m, now);

        eventSeat.Id.Should().NotBeEmpty();
        eventSeat.EventId.Should().Be(eventId);
        eventSeat.SeatId.Should().Be(seatId);
        eventSeat.Price.Should().Be(99.99m);
        eventSeat.Status.Should().Be(EventSeatStatus.Available);
        eventSeat.CreatedAt.Should().Be(now);
        eventSeat.UpdatedAt.Should().BeNull();
    }
}
