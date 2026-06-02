using EventTicketHub.Domain.Common;

namespace EventTicketHub.Domain.Entities;

public sealed class Ticket : BaseEntity
{
    public Guid ReservationId { get; private set; }
    public Guid EventSeatId { get; private set; }
    public Guid UserId { get; private set; }
    public string QrCode { get; private set; }
    public DateTime IssuedAt { get; private set; }

    private Ticket(Guid id, Guid reservationId, Guid eventSeatId, Guid userId, string qrCode, DateTime issuedAt)
        : base(id, issuedAt)
    {
        ReservationId = reservationId;
        EventSeatId = eventSeatId;
        UserId = userId;
        QrCode = qrCode;
        IssuedAt = issuedAt;
    }

    public static Ticket Create(Guid reservationId, Guid eventSeatId, Guid userId, string qrCode, DateTime issuedAt)
    {
        if (reservationId == Guid.Empty)
            throw new DomainException("ReservationId is required.");
        if (eventSeatId == Guid.Empty)
            throw new DomainException("EventSeatId is required.");
        if (userId == Guid.Empty)
            throw new DomainException("UserId is required.");
        if (string.IsNullOrWhiteSpace(qrCode))
            throw new DomainException("QR code is required.");

        return new Ticket(Guid.NewGuid(), reservationId, eventSeatId, userId, qrCode.Trim(), issuedAt);
    }
}
