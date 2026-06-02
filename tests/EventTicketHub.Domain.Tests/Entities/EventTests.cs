using EventTicketHub.Domain.Entities;
using EventTicketHub.Domain.Enums;
using FluentAssertions;

namespace EventTicketHub.Domain.Tests.Entities;

public class EventTests
{
    [Fact]
    public void Create_WithValidData_SetsPropertiesAndDraftStatus()
    {
        var now = DateTime.UtcNow;
        var venueId = Guid.NewGuid();
        var startsAt = now.AddDays(30);
        var endsAt = startsAt.AddHours(4);

        var evt = Event.Create("Rock Koncert", "Najlepszy koncert roku", startsAt, endsAt, venueId, now);

        evt.Id.Should().NotBeEmpty();
        evt.Title.Should().Be("Rock Koncert");
        evt.Description.Should().Be("Najlepszy koncert roku");
        evt.StartsAt.Should().Be(startsAt);
        evt.EndsAt.Should().Be(endsAt);
        evt.VenueId.Should().Be(venueId);
        evt.Status.Should().Be(EventStatus.Draft);
        evt.CreatedAt.Should().Be(now);
        evt.UpdatedAt.Should().BeNull();
    }
}
