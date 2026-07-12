using EventTicketHub.Domain.Entities;

namespace EventTicketHub.Application.Events.Dtos;

internal static class EventMappingExtensions
{
    internal static EventDetailsDto ToDetailsDto(this Event @event, int availableSeatsCount) =>
        new(@event.Id, @event.Title, @event.Description, @event.StartsAt, @event.EndsAt,
            @event.VenueId, @event.Status.ToString(), availableSeatsCount,
            @event.CreatedAt, @event.UpdatedAt);

    internal static EventListItemDto ToListItemDto(this Event @event) =>
        new(@event.Id, @event.Title, @event.StartsAt, @event.EndsAt, @event.Status.ToString());
}
