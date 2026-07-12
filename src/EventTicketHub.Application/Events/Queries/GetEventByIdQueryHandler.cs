using EventTicketHub.Application.Common.Exceptions;
using EventTicketHub.Application.Common.Interfaces;
using EventTicketHub.Application.Events.Dtos;
using EventTicketHub.Domain.Entities;
using MediatR;

namespace EventTicketHub.Application.Events.Queries;

internal sealed class GetEventByIdQueryHandler : IRequestHandler<GetEventByIdQuery, EventDetailsDto>
{
    private readonly IEventRepository _eventRepository;

    public GetEventByIdQueryHandler(IEventRepository eventRepository)
        => _eventRepository = eventRepository;

    public async Task<EventDetailsDto> Handle(GetEventByIdQuery query, CancellationToken cancellationToken)
    {
        var @event = await _eventRepository.GetByIdAsync(query.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Event), query.Id);

        var availableSeatsCount = await _eventRepository.GetAvailableSeatsCountAsync(query.Id, cancellationToken);

        return @event.ToDetailsDto(availableSeatsCount);
    }
}
