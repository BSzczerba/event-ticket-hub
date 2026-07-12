using EventTicketHub.Application.Common.Exceptions;
using EventTicketHub.Application.Common.Interfaces;
using EventTicketHub.Application.Events.Commands;
using EventTicketHub.Domain.Entities;
using EventTicketHub.Domain.Enums;
using FluentAssertions;
using MediatR;
using NSubstitute;
using NSubstitute.ReturnsExtensions;

namespace EventTicketHub.Application.Tests.Events;

public sealed class CancelEventCommandHandlerTests
{
    private readonly IEventRepository _eventRepository = Substitute.For<IEventRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider _dateTimeProvider = Substitute.For<IDateTimeProvider>();
    private readonly CancelEventCommandHandler _handler;

    private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public CancelEventCommandHandlerTests()
    {
        _dateTimeProvider.UtcNow.Returns(Now);
        _handler = new CancelEventCommandHandler(_eventRepository, _unitOfWork, _dateTimeProvider);
    }

    [Fact]
    public async Task Handle_published_event_cancels_and_saves()
    {
        var publishedEvent = Event.Create("Concert", "Desc", Now.AddDays(10), Now.AddDays(10).AddHours(4), Guid.NewGuid(), Now.AddDays(-1));
        publishedEvent.Publish(Now.AddDays(-1).AddMinutes(1));
        _eventRepository.GetByIdAsync(publishedEvent.Id, Arg.Any<CancellationToken>()).Returns(publishedEvent);

        var result = await _handler.Handle(new CancelEventCommand(publishedEvent.Id), CancellationToken.None);

        result.Should().Be(Unit.Value);
        publishedEvent.Status.Should().Be(EventStatus.Cancelled);
        _eventRepository.Received(1).Update(publishedEvent);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_nonexistent_event_throws_NotFoundException()
    {
        _eventRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).ReturnsNull();

        var act = async () => await _handler.Handle(new CancelEventCommand(Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
