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

public sealed class PublishEventCommandHandlerTests
{
    private readonly IEventRepository _eventRepository = Substitute.For<IEventRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider _dateTimeProvider = Substitute.For<IDateTimeProvider>();
    private readonly PublishEventCommandHandler _handler;

    private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public PublishEventCommandHandlerTests()
    {
        _dateTimeProvider.UtcNow.Returns(Now);
        _handler = new PublishEventCommandHandler(_eventRepository, _unitOfWork, _dateTimeProvider);
    }

    [Fact]
    public async Task Handle_draft_event_publishes_and_saves()
    {
        var draftEvent = Event.Create("Concert", "Desc", Now.AddDays(10), Now.AddDays(10).AddHours(4), Guid.NewGuid(), Now.AddDays(-1));
        _eventRepository.GetByIdAsync(draftEvent.Id, Arg.Any<CancellationToken>()).Returns(draftEvent);

        var result = await _handler.Handle(new PublishEventCommand(draftEvent.Id), CancellationToken.None);

        result.Should().Be(Unit.Value);
        draftEvent.Status.Should().Be(EventStatus.Published);
        _eventRepository.Received(1).Update(draftEvent);
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_nonexistent_event_throws_NotFoundException()
    {
        _eventRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).ReturnsNull();

        var act = async () => await _handler.Handle(new PublishEventCommand(Guid.NewGuid()), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
