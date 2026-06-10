using EventTicketHub.Application.Common.Interfaces;
using EventTicketHub.Application.Events.Commands;
using FluentAssertions;
using FluentValidation.TestHelper;
using NSubstitute;

namespace EventTicketHub.Application.Tests.Events;

public sealed class CreateEventCommandValidatorTests
{
    private readonly IDateTimeProvider _dateTimeProvider = Substitute.For<IDateTimeProvider>();
    private readonly CreateEventCommandValidator _validator;

    public CreateEventCommandValidatorTests()
    {
        _dateTimeProvider.UtcNow.Returns(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc));
        _validator = new CreateEventCommandValidator(_dateTimeProvider);
    }

    [Fact]
    public void Valid_command_passes_validation()
    {
        var command = new CreateEventCommand(
            Title: "Rock Concert",
            Description: "A great rock concert",
            StartsAt: new DateTime(2026, 6, 1, 18, 0, 0, DateTimeKind.Utc),
            EndsAt: new DateTime(2026, 6, 1, 22, 0, 0, DateTimeKind.Utc),
            VenueId: Guid.NewGuid());

        var result = _validator.TestValidate(command);

        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Empty_title_fails_validation()
    {
        var command = new CreateEventCommand(
            Title: "",
            Description: "A great rock concert",
            StartsAt: new DateTime(2026, 6, 1, 18, 0, 0, DateTimeKind.Utc),
            EndsAt: new DateTime(2026, 6, 1, 22, 0, 0, DateTimeKind.Utc),
            VenueId: Guid.NewGuid());

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.Title);
    }

    [Fact]
    public void EndsAt_before_StartsAt_fails_validation()
    {
        var command = new CreateEventCommand(
            Title: "Rock Concert",
            Description: "A great rock concert",
            StartsAt: new DateTime(2026, 6, 1, 22, 0, 0, DateTimeKind.Utc),
            EndsAt: new DateTime(2026, 6, 1, 18, 0, 0, DateTimeKind.Utc),
            VenueId: Guid.NewGuid());

        var result = _validator.TestValidate(command);

        result.ShouldHaveValidationErrorFor(x => x.EndsAt);
    }
}
