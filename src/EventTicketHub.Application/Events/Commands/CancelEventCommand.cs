using MediatR;

namespace EventTicketHub.Application.Events.Commands;

public sealed record CancelEventCommand(Guid Id) : IRequest<Unit>;
