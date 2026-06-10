using MediatR;

namespace EventTicketHub.Application.Events.Commands;

public sealed record CreateEventCommand(
    string Title,
    string Description,
    DateTime StartsAt,
    DateTime EndsAt,
    Guid VenueId) : IRequest<Guid>;
