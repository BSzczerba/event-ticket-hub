using EventTicketHub.Domain.Common;
using EventTicketHub.Domain.Enums;

namespace EventTicketHub.Domain.Entities;

public sealed class Event : BaseEntity
{
    public string Title { get; private set; }
    public string Description { get; private set; }
    public DateTime StartsAt { get; private set; }
    public DateTime EndsAt { get; private set; }
    public Guid VenueId { get; private set; }
    public EventStatus Status { get; private set; }

    private Event(Guid id, string title, string description, DateTime startsAt, DateTime endsAt, Guid venueId, DateTime createdAt)
        : base(id, createdAt)
    {
        Title = title;
        Description = description;
        StartsAt = startsAt;
        EndsAt = endsAt;
        VenueId = venueId;
        Status = EventStatus.Draft;
    }

    public static Event Create(string title, string description, DateTime startsAt, DateTime endsAt, Guid venueId, DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Event title is required.");
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("Event description is required.");
        if (venueId == Guid.Empty)
            throw new DomainException("VenueId is required.");
        if (startsAt >= endsAt)
            throw new DomainException("Event must end after it starts.");
        if (startsAt <= createdAt)
            throw new DomainException("Event must start in the future.");

        return new Event(Guid.NewGuid(), title.Trim(), description.Trim(), startsAt, endsAt, venueId, createdAt);
    }

    public void Publish(DateTime updatedAt)
    {
        if (Status != EventStatus.Draft)
            throw new DomainException("Only draft events can be published.");

        Status = EventStatus.Published;
        SetUpdatedAt(updatedAt);
    }

    public void Cancel(DateTime updatedAt)
    {
        if (Status != EventStatus.Published)
            throw new DomainException("Only published events can be cancelled.");

        Status = EventStatus.Cancelled;
        SetUpdatedAt(updatedAt);
    }

    public void UpdateDetails(string title, string description, DateTime startsAt, DateTime endsAt, DateTime updatedAt)
    {
        if (Status != EventStatus.Draft)
            throw new DomainException("Only draft events can be edited.");
        if (string.IsNullOrWhiteSpace(title))
            throw new DomainException("Event title is required.");
        if (string.IsNullOrWhiteSpace(description))
            throw new DomainException("Event description is required.");
        if (startsAt <= updatedAt)
            throw new DomainException("Event must start in the future.");
        if (startsAt >= endsAt)
            throw new DomainException("Event must end after it starts.");

        Title = title.Trim();
        Description = description.Trim();
        StartsAt = startsAt;
        EndsAt = endsAt;
        SetUpdatedAt(updatedAt);
    }
}
