using EventTicketHub.Domain.Common;

namespace EventTicketHub.Domain.Entities;

public sealed class Venue : BaseEntity
{
    public string Name { get; private set; }
    public string Address { get; private set; }

    private Venue(Guid id, string name, string address, DateTime createdAt)
        : base(id, createdAt)
    {
        Name = name;
        Address = address;
    }

    public static Venue Create(string name, string address, DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Venue name is required.");
        if (string.IsNullOrWhiteSpace(address))
            throw new DomainException("Venue address is required.");

        return new Venue(Guid.NewGuid(), name.Trim(), address.Trim(), createdAt);
    }
}
