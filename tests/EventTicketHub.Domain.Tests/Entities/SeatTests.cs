using EventTicketHub.Domain.Entities;
using FluentAssertions;

namespace EventTicketHub.Domain.Tests.Entities;

public class SeatTests
{
    [Fact]
    public void Create_WithValidData_SetsProperties()
    {
        var now = DateTime.UtcNow;
        var venueId = Guid.NewGuid();

        var seat = Seat.Create(venueId, "A", "1", 5, now);

        seat.Id.Should().NotBeEmpty();
        seat.VenueId.Should().Be(venueId);
        seat.Section.Should().Be("A");
        seat.Row.Should().Be("1");
        seat.Number.Should().Be(5);
        seat.CreatedAt.Should().Be(now);
    }
}
