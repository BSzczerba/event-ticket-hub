using EventTicketHub.Application.Common.Interfaces;
using EventTicketHub.Application.Events.Commands;
using EventTicketHub.Domain.Entities;
using FluentAssertions;
using NSubstitute;

namespace EventTicketHub.Application.Tests.Events;

public sealed class CreateEventCommandHandlerTests
{
    private readonly IEventRepository _eventRepository = Substitute.For<IEventRepository>();
    private readonly IUnitOfWork _unitOfWork = Substitute.For<IUnitOfWork>();
    private readonly IDateTimeProvider _dateTimeProvider = Substitute.For<IDateTimeProvider>();
    private readonly CreateEventCommandHandler _handler;

    public CreateEventCommandHandlerTests()
    {
        _dateTimeProvider.UtcNow.Returns(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        _handler = new CreateEventCommandHandler(_eventRepository, _unitOfWork, _dateTimeProvider);
    }

    [Fact]
    public async Task Handle_valid_command_returns_new_event_id()
    {
        var command = new CreateEventCommand(
            Title: "Jazz Night",
            Description: "A soothing jazz evening",
            StartsAt: new DateTime(2026, 8, 1, 19, 0, 0, DateTimeKind.Utc),
            EndsAt: new DateTime(2026, 8, 1, 23, 0, 0, DateTimeKind.Utc),
            VenueId: Guid.NewGuid());

        var result = await _handler.Handle(command, CancellationToken.None);

        result.Should().NotBeEmpty();
        await _eventRepository.Received(1).AddAsync(Arg.Is<Event>(e => e.Title == "Jazz Night"), Arg.Any<CancellationToken>());
        await _unitOfWork.Received(1).SaveChangesAsync(Arg.Any<CancellationToken>());
    }
}
