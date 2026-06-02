using EventTicketHub.Domain.Common;
using EventTicketHub.Domain.Enums;

namespace EventTicketHub.Domain.Entities;

public sealed class Reservation : BaseEntity
{
    private static readonly TimeSpan ExpirationWindow = TimeSpan.FromMinutes(15);

    public Guid EventSeatId { get; private set; }
    public Guid UserId { get; private set; }
    public ReservationStatus Status { get; private set; }
    public DateTime ExpiresAt { get; private set; }

    private Reservation(Guid id, Guid eventSeatId, Guid userId, DateTime expiresAt, DateTime createdAt)
        : base(id, createdAt)
    {
        EventSeatId = eventSeatId;
        UserId = userId;
        Status = ReservationStatus.Pending;
        ExpiresAt = expiresAt;
    }

    public static Reservation Create(Guid eventSeatId, Guid userId, DateTime createdAt)
    {
        if (eventSeatId == Guid.Empty)
            throw new DomainException("EventSeatId is required.");
        if (userId == Guid.Empty)
            throw new DomainException("UserId is required.");

        return new Reservation(Guid.NewGuid(), eventSeatId, userId, createdAt.Add(ExpirationWindow), createdAt);
    }

    public void Confirm(DateTime updatedAt)
    {
        if (Status != ReservationStatus.Pending)
            throw new DomainException("Only pending reservations can be confirmed.");

        Status = ReservationStatus.Confirmed;
        SetUpdatedAt(updatedAt);
    }

    public void Expire(DateTime updatedAt)
    {
        if (Status != ReservationStatus.Pending)
            throw new DomainException("Only pending reservations can expire.");

        Status = ReservationStatus.Expired;
        SetUpdatedAt(updatedAt);
    }

    public void Cancel(DateTime updatedAt)
    {
        if (Status != ReservationStatus.Pending)
            throw new DomainException("Only pending reservations can be cancelled.");

        Status = ReservationStatus.Cancelled;
        SetUpdatedAt(updatedAt);
    }
}
