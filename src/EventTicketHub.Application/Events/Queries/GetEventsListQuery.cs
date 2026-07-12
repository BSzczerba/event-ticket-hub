using EventTicketHub.Application.Common.Models;
using EventTicketHub.Application.Events.Dtos;
using EventTicketHub.Domain.Enums;
using MediatR;

namespace EventTicketHub.Application.Events.Queries;

public sealed record GetEventsListQuery(
    EventStatus? Status,
    DateTime? DateFrom,
    DateTime? DateTo,
    int Page,
    int PageSize) : IRequest<PagedResult<EventListItemDto>>;
