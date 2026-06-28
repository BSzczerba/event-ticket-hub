using EventTicketHub.Application.Events.Commands;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace EventTicketHub.Api.Controllers;

[ApiController]
[Route("api/events")]
public sealed class EventsController(IMediator mediator) : ControllerBase
{
    [HttpPost]
    [ProducesResponseType(typeof(Guid), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Create([FromBody] CreateEventRequest request, CancellationToken ct)
    {
        var command = new CreateEventCommand(
            request.Title,
            request.Description,
            request.StartsAt,
            request.EndsAt,
            request.VenueId);

        var id = await mediator.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id }, id);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public IActionResult GetById(Guid id) => NotFound();
}

public sealed record CreateEventRequest(
    string Title,
    string Description,
    DateTime StartsAt,
    DateTime EndsAt,
    Guid VenueId);
