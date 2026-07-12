using EventTicketHub.Application.Common.Exceptions;
using EventTicketHub.Application.Common.Interfaces;
using EventTicketHub.Application.Events.Commands;
using EventTicketHub.Domain.Entities;
using FluentAssertions;
using MediatR;
using NSubstitute;
using NSubstitute.ReturnsExtensions;

namespace EventTicketHub.Application.Tests.Events;

public sealed class UpdateEventCommandHandlerTests
{
    private readonly IEventRepository _eventRepository = Substitute.For<IEventRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider _dateTimeProvider = Substitute.For<IDateTimeProvider>();
    private readonly UpdateEventCommandHandler _handler;

    private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public UpdateEventCommandHandlerTests()
    {
        _dateTimeProvider.UtcNow.Returns(Now);
        _handler = new UpdateEventCommandHandler(_eventRepository, _unitOfWork, _dateTimeProvider);
    }

    [Fact]
    public async Task Handle_existing_draft_event_updates_and_saves()
    {
        var existingEvent = Event.Create("Old", "Desc", Now.AddDays(10), Now.AddDays(10).AddHours(4), Guid.NewGuid(), Now.AddDays(-1));
        _eventRepository.GetByIdAsync(existingEvent.Id, Arg.Any<CancellationToken>()).Returns(existingEvent);

        var command = new UpdateEventCommand(
            existingEvent.Id, "New Title", "New Desc",
            Now.AddDays(20), Now.AddDays(20).AddHours(3));

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().Be(Unit.Value);
        _eventRepository.Received(1).Update(Arg.Is<Event>(e => e.Title == "New Title"));
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_nonexistent_event_throws_NotFoundException()
    {
        _eventRepository.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).ReturnsNull();

        var command = new UpdateEventCommand(
            Guid.NewGuid(), "Title", "Desc",
            Now.AddDays(10), Now.AddDays(10).AddHours(4));

        var act = async () => await _handler.Handle(command, CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }
}
