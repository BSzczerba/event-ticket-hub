using EventTicketHub.Domain.Common;

namespace EventTicketHub.Domain.Entities;

public sealed class Seat : BaseEntity
{
    public Guid VenueId { get; private set; }
    public string Section { get; private set; }
    public string Row { get; private set; }
    public int Number { get; private set; }

    private Seat(Guid id, Guid venueId, string section, string row, int number, DateTime createdAt)
        : base(id, createdAt)
    {
        VenueId = venueId;
        Section = section;
        Row = row;
        Number = number;
    }

    public static Seat Create(Guid venueId, string section, string row, int number, DateTime createdAt)
    {
        if (venueId == Guid.Empty)
            throw new DomainException("VenueId is required.");
        if (string.IsNullOrWhiteSpace(section))
            throw new DomainException("Section is required.");
        if (string.IsNullOrWhiteSpace(row))
            throw new DomainException("Row is required.");
        if (number <= 0)
            throw new DomainException("Seat number must be positive.");

        return new Seat(Guid.NewGuid(), venueId, section.Trim(), row.Trim(), number, createdAt);
    }
}
