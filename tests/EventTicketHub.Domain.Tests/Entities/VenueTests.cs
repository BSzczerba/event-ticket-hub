using EventTicketHub.Domain.Entities;
using FluentAssertions;

namespace EventTicketHub.Domain.Tests.Entities;

public class VenueTests
{
    [Fact]
    public void Create_WithValidData_SetsProperties()
    {
        var now = DateTime.UtcNow;

        var venue = Venue.Create("Hala Stulecia", "ul. Wystawowa 1, Wrocław", now);

        venue.Id.Should().NotBeEmpty();
        venue.Name.Should().Be("Hala Stulecia");
        venue.Address.Should().Be("ul. Wystawowa 1, Wrocław");
        venue.CreatedAt.Should().Be(now);
        venue.UpdatedAt.Should().BeNull();
    }
}
