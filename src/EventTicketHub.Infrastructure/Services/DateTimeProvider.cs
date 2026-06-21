using EventTicketHub.Application.Common.Interfaces;

namespace EventTicketHub.Infrastructure.Services;

internal sealed class DateTimeProvider : IDateTimeProvider
{
    public DateTime UtcNow => DateTime.UtcNow;
}
