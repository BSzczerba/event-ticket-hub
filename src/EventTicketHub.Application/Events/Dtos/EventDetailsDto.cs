namespace EventTicketHub.Application.Events.Dtos;

public sealed record EventDetailsDto(
    Guid Id,
    string Title,
    string Description,
    DateTime StartsAt,
    DateTime EndsAt,
    Guid VenueId,
    string Status,
    int AvailableSeatsCount,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
