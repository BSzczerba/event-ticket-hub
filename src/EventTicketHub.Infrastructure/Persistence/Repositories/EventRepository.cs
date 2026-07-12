using EventTicketHub.Application.Common.Interfaces;
using EventTicketHub.Domain.Entities;
using EventTicketHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventTicketHub.Infrastructure.Persistence.Repositories;

internal sealed class EventRepository : IEventRepository
{
    private readonly EventTicketHubDbContext _context;

    public EventRepository(EventTicketHubDbContext context)
        => _context = context;

    public async Task<Event?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _context.Events.FindAsync([id], cancellationToken);

    public async Task<IReadOnlyList<Event>> GetPublishedAsync(CancellationToken cancellationToken = default)
        => await _context.Events
            .Where(e => e.Status == EventStatus.Published)
            .ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<Event> Items, int TotalCount)> GetPagedAsync(
        EventStatus? status,
        DateTime? dateFrom,
        DateTime? dateTo,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Events.AsNoTracking();

        if (status.HasValue)
            query = query.Where(e => e.Status == status.Value);
        if (dateFrom.HasValue)
            query = query.Where(e => e.StartsAt >= dateFrom.Value);
        if (dateTo.HasValue)
            query = query.Where(e => e.StartsAt <= dateTo.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(e => e.StartsAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<int> GetAvailableSeatsCountAsync(Guid eventId, CancellationToken cancellationToken = default)
        => await _context.EventSeats
            .AsNoTracking()
            .CountAsync(
                es => es.EventId == eventId && es.Status == EventSeatStatus.Available,
                cancellationToken);

    public async Task AddAsync(Event @event, CancellationToken cancellationToken = default)
        => await _context.Events.AddAsync(@event, cancellationToken);

    public void Update(Event @event)
        => _context.Events.Update(@event);
}
