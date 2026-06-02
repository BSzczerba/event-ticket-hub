using EventTicketHub.Domain.Common;

namespace EventTicketHub.Domain.Entities;

public sealed class User : BaseEntity
{
    public string Email { get; private set; }
    public string FullName { get; private set; }

    private User(Guid id, string email, string fullName, DateTime createdAt)
        : base(id, createdAt)
    {
        Email = email;
        FullName = fullName;
    }

    public static User Create(string email, string fullName, DateTime createdAt)
    {
        if (string.IsNullOrWhiteSpace(email))
            throw new DomainException("Email is required.");
        if (string.IsNullOrWhiteSpace(fullName))
            throw new DomainException("Full name is required.");

        return new User(Guid.NewGuid(), email.Trim(), fullName.Trim(), createdAt);
    }
}
