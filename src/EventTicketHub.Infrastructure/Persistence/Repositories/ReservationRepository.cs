using EventTicketHub.Application.Common.Interfaces;
using EventTicketHub.Domain.Entities;
using EventTicketHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventTicketHub.Infrastructure.Persistence.Repositories;

internal sealed class ReservationRepository : IReservationRepository
{
    private readonly EventTicketHubDbContext _context;

    public ReservationRepository(EventTicketHubDbContext context)
        => _context = context;

    public async Task<Reservation?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _context.Reservations.FindAsync([id], cancellationToken);

    public async Task<IReadOnlyList<Reservation>> GetActiveByUserAsync(Guid userId, CancellationToken cancellationToken = default)
        => await _context.Reservations
            .Where(r => r.UserId == userId && r.Status == ReservationStatus.Pending)
            .ToListAsync(cancellationToken);

    public async Task AddAsync(Reservation reservation, CancellationToken cancellationToken = default)
        => await _context.Reservations.AddAsync(reservation, cancellationToken);
}
