namespace EventTicketHub.Application.Events.Dtos;

public sealed record EventListItemDto(
    Guid Id,
    string Title,
    DateTime StartsAt,
    DateTime EndsAt,
    string Status);
