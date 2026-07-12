using MediatR;

namespace EventTicketHub.Application.Events.Commands;

public sealed record UpdateEventCommand(
    Guid Id,
    string Title,
    string Description,
    DateTime StartsAt,
    DateTime EndsAt) : IRequest<Unit>;
