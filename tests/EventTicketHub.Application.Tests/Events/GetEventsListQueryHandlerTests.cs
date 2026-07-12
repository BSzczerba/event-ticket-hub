using EventTicketHub.Application.Common.Interfaces;
using EventTicketHub.Application.Events.Queries;
using EventTicketHub.Domain.Entities;
using EventTicketHub.Domain.Enums;
using FluentAssertions;
using NSubstitute;

namespace EventTicketHub.Application.Tests.Events;

public sealed class GetEventsListQueryHandlerTests
{
    private readonly IEventRepository _eventRepository = Substitute.For<IEventRepository>();
    private readonly GetEventsListQueryHandler _handler;

    private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public GetEventsListQueryHandlerTests()
    {
        _handler = new GetEventsListQueryHandler(_eventRepository);
    }

    [Fact]
    public async Task Handle_returns_paged_result_with_correct_metadata()
    {
        var events = new List<Event>
        {
            Event.Create("Concert A", "Desc", Now.AddDays(10), Now.AddDays(10).AddHours(4), Guid.NewGuid(), Now.AddDays(-1)),
            Event.Create("Concert B", "Desc", Now.AddDays(11), Now.AddDays(11).AddHours(4), Guid.NewGuid(), Now.AddDays(-1)),
        };
        _eventRepository
            .GetPagedAsync(null, null, null, 1, 20, Arg.Any<CancellationToken>())
            .Returns((events, 2));

        var query = new GetEventsListQuery(null, null, null, 1, 20);
        var result = await _handler.Handle(query, CancellationToken.None);

        result.Items.Should().HaveCount(2);
        result.TotalCount.Should().Be(2);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(20);
        result.TotalPages.Should().Be(1);
    }

    [Fact]
    public async Task Handle_with_status_filter_passes_filter_to_repository()
    {
        _eventRepository
            .GetPagedAsync(EventStatus.Published, null, null, 1, 20, Arg.Any<CancellationToken>())
            .Returns((new List<Event>(), 0));

        var query = new GetEventsListQuery(EventStatus.Published, null, null, 1, 20);
        await _handler.Handle(query, CancellationToken.None);

        await _eventRepository.Received(1).GetPagedAsync(
            EventStatus.Published, null, null, 1, 20, Arg.Any<CancellationToken>());
    }
}
