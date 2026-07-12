using EventTicketHub.Application.Common.Exceptions;
using EventTicketHub.Application.Common.Interfaces;
using EventTicketHub.Application.Events.Queries;
using EventTicketHub.Domain.Entities;
using FluentAssertions;
using NSubstitute;
using NSubstitute.ReturnsExtensions;

namespace EventTicketHub.Application.Tests.Events;

public sealed class GetEventByIdQueryHandlerTests
{
    private readonly IEventRepository _eventRepository = Substitute.For<IEventRepository>();
    private readonly GetEventByIdQueryHandler _handler;

    private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public GetEventByIdQueryHandlerTests()
    {
        _handler = new GetEventByIdQueryHandler(_eventRepository);
    }

    [Fact]
    public async Task Handle_existing_event_returns_dto_with_available_seats_count()
    {
        var evt = Event.Create("Jazz Night", "Desc", Now.AddDays(10), Now.AddDays(10).AddHours(4), Guid.NewGuid(), Now.AddDays(-1));
        _eventRepository.GetByIdAsync(evt.Id, Arg.Any<CancellationToken>()).Returns(evt);
        _eventRepository.GetAvailableSeatsCountAsync(evt.Id, Arg.Any<CancellationToken>()).Returns(42);

        var result = await _handler.Handle(new GetEventByIdQuery(evt.Id), CancellationToken.None);

        result.Id.Should().Be(evt.Id);
        result.Title.Should().Be("Jazz Night");
        result.AvailableSeatsCount.Should().Be(42);
        result.Status.Should().Be("Draft");
    }

    [Fact]
    public async Task Handle_nonexistent_event_throws_NotFoundException()
    {
        _eventRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).ReturnsNull();

        var act = async () => await _handler.Handle(new GetEventByIdQuery(Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
