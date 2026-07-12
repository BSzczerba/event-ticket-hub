using EventTicketHub.Application.Events.Dtos;
using MediatR;

namespace EventTicketHub.Application.Events.Queries;

public sealed record GetEventByIdQuery(Guid Id) : IRequest<EventDetailsDto>;
