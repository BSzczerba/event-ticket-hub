using EventTicketHub.Domain.Entities;
using FluentAssertions;

namespace EventTicketHub.Domain.Tests.Entities;

public class TicketTests
{
    [Fact]
    public void Create_WithValidData_SetsProperties()
    {
        var issuedAt = DateTime.UtcNow;
        var reservationId = Guid.NewGuid();
        var eventSeatId = Guid.NewGuid();
        var userId = Guid.NewGuid();
        const string qrCode = "QR-ABC-123";

        var ticket = Ticket.Create(reservationId, eventSeatId, userId, qrCode, issuedAt);

        ticket.Id.Should().NotBeEmpty();
        ticket.ReservationId.Should().Be(reservationId);
        ticket.EventSeatId.Should().Be(eventSeatId);
        ticket.UserId.Should().Be(userId);
        ticket.QrCode.Should().Be(qrCode);
        ticket.IssuedAt.Should().Be(issuedAt);
        ticket.CreatedAt.Should().Be(issuedAt);
    }
}
