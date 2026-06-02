using EventTicketHub.Domain.Entities;
using FluentAssertions;

namespace EventTicketHub.Domain.Tests.Entities;

public class UserTests
{
    [Fact]
    public void Create_WithValidData_SetsProperties()
    {
        var now = DateTime.UtcNow;

        var user = User.Create("jan@example.com", "Jan Kowalski", now);

        user.Id.Should().NotBeEmpty();
        user.Email.Should().Be("jan@example.com");
        user.FullName.Should().Be("Jan Kowalski");
        user.CreatedAt.Should().Be(now);
        user.UpdatedAt.Should().BeNull();
    }
}
