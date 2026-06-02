using EventTicketHub.Domain.Common;
using EventTicketHub.Domain.Enums;

namespace EventTicketHub.Domain.Entities;

public sealed class EventSeat : BaseEntity
{
    public Guid EventId { get; private set; }
    public Guid SeatId { get; private set; }
    public decimal Price { get; private set; }
    public EventSeatStatus Status { get; private set; }

    private EventSeat(Guid id, Guid eventId, Guid seatId, decimal price, DateTime createdAt)
        : base(id, createdAt)
    {
        EventId = eventId;
        SeatId = seatId;
        Price = price;
        Status = EventSeatStatus.Available;
    }

    public static EventSeat Create(Guid eventId, Guid seatId, decimal price, DateTime createdAt)
    {
        if (eventId == Guid.Empty)
            throw new DomainException("EventId is required.");
        if (seatId == Guid.Empty)
            throw new DomainException("SeatId is required.");
        if (price < 0)
            throw new DomainException("Price cannot be negative.");

        return new EventSeat(Guid.NewGuid(), eventId, seatId, price, createdAt);
    }

    public void Reserve(DateTime updatedAt)
    {
        if (Status != EventSeatStatus.Available)
            throw new DomainException("Seat is not available.");

        Status = EventSeatStatus.Reserved;
        SetUpdatedAt(updatedAt);
    }

    public void Release(DateTime updatedAt)
    {
        if (Status != EventSeatStatus.Reserved)
            throw new DomainException("Only reserved seats can be released.");

        Status = EventSeatStatus.Available;
        SetUpdatedAt(updatedAt);
    }

    public void Sell(DateTime updatedAt)
    {
        if (Status != EventSeatStatus.Reserved)
            throw new DomainException("Only reserved seats can be sold.");

        Status = EventSeatStatus.Sold;
        SetUpdatedAt(updatedAt);
    }
}
