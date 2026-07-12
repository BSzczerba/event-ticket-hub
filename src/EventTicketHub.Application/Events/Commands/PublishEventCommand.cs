using MediatR;

namespace EventTicketHub.Application.Events.Commands;

public sealed record PublishEventCommand(Guid Id) : IRequest<Unit>;
