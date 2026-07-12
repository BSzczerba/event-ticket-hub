using EventTicketHub.Application.Common.Exceptions;
using EventTicketHub.Application.Common.Interfaces;
using EventTicketHub.Domain.Entities;
using MediatR;

namespace EventTicketHub.Application.Events.Commands;

internal sealed class UpdateEventCommandHandler : IRequestHandler<UpdateEventCommand, Unit>
{
    private readonly IEventRepository _eventRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public UpdateEventCommandHandler(
        IEventRepository eventRepository,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _eventRepository = eventRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Unit> Handle(UpdateEventCommand command, CancellationToken cancellationToken)
    {
        var @event = await _eventRepository.GetByIdAsync(command.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Event), command.Id);

        @event.UpdateDetails(
            command.Title,
            command.Description,
            command.StartsAt,
            command.EndsAt,
            _dateTimeProvider.UtcNow);

        _eventRepository.Update(@event);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
