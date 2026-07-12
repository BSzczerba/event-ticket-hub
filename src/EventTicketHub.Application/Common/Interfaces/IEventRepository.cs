using EventTicketHub.Domain.Entities;
using EventTicketHub.Domain.Enums;

namespace EventTicketHub.Application.Common.Interfaces;

public interface IEventRepository
{
    Task<Event?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Event>> GetPublishedAsync(CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Event> Items, int TotalCount)> GetPagedAsync(
        EventStatus? status,
        DateTime? dateFrom,
        DateTime? dateTo,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<int> GetAvailableSeatsCountAsync(Guid eventId, CancellationToken cancellationToken = default);
    Task AddAsync(Event @event, CancellationToken cancellationToken = default);
    void Update(Event @event);
}
