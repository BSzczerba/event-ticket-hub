using EventTicketHub.Domain.Entities;
using EventTicketHub.Domain.Enums;
using FluentAssertions;

namespace EventTicketHub.Domain.Tests.Entities;

public class ReservationTests
{
    [Fact]
    public void Create_WithValidData_SetsPendingStatusAndExpiresInFifteenMinutes()
    {
        var now = DateTime.UtcNow;
        var eventSeatId = Guid.NewGuid();
        var userId = Guid.NewGuid();

        var reservation = Reservation.Create(eventSeatId, userId, now);

        reservation.Id.Should().NotBeEmpty();
        reservation.EventSeatId.Should().Be(eventSeatId);
        reservation.UserId.Should().Be(userId);
        reservation.Status.Should().Be(ReservationStatus.Pending);
        reservation.ExpiresAt.Should().Be(now.AddMinutes(15));
        reservation.CreatedAt.Should().Be(now);
        reservation.UpdatedAt.Should().BeNull();
    }
}
