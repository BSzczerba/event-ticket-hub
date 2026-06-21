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

    public async Task AddAsync(Event @event, CancellationToken cancellationToken = default)
        => await _context.Events.AddAsync(@event, cancellationToken);

    public void Update(Event @event)
        => _context.Events.Update(@event);
}
