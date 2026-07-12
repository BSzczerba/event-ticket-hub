using EventTicketHub.Application.Common.Interfaces;
using EventTicketHub.Application.Common.Models;
using EventTicketHub.Application.Events.Dtos;
using MediatR;

namespace EventTicketHub.Application.Events.Queries;

internal sealed class GetEventsListQueryHandler : IRequestHandler<GetEventsListQuery, PagedResult<EventListItemDto>>
{
    private readonly IEventRepository _eventRepository;

    public GetEventsListQueryHandler(IEventRepository eventRepository)
        => _eventRepository = eventRepository;

    public async Task<PagedResult<EventListItemDto>> Handle(GetEventsListQuery query, CancellationToken cancellationToken)
    {
        var (items, totalCount) = await _eventRepository.GetPagedAsync(
            query.Status,
            query.DateFrom,
            query.DateTo,
            query.Page,
            query.PageSize,
            cancellationToken);

        var dtos = items.Select(e => e.ToListItemDto()).ToList();

        return new PagedResult<EventListItemDto>(dtos, query.Page, query.PageSize, totalCount);
    }
}
