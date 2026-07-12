using EventTicketHub.Domain.Common;
using EventTicketHub.Domain.Entities;
using EventTicketHub.Domain.Enums;
using FluentAssertions;

namespace EventTicketHub.Domain.Tests.Entities;

public class EventTests
{
    [Fact]
    public void Create_WithValidData_SetsPropertiesAndDraftStatus()
    {
        var now = DateTime.UtcNow;
        var venueId = Guid.NewGuid();
        var startsAt = now.AddDays(30);
        var endsAt = startsAt.AddHours(4);

        var evt = Event.Create("Rock Koncert", "Najlepszy koncert roku", startsAt, endsAt, venueId, now);

        evt.Id.Should().NotBeEmpty();
        evt.Title.Should().Be("Rock Koncert");
        evt.Description.Should().Be("Najlepszy koncert roku");
        evt.StartsAt.Should().Be(startsAt);
        evt.EndsAt.Should().Be(endsAt);
        evt.VenueId.Should().Be(venueId);
        evt.Status.Should().Be(EventStatus.Draft);
        evt.CreatedAt.Should().Be(now);
        evt.UpdatedAt.Should().BeNull();
    }

    [Fact]
    public void Publish_from_Draft_changes_status_to_Published()
    {
        var now = DateTime.UtcNow;
        var evt = Event.Create("Concert", "Desc", now.AddDays(10), now.AddDays(10).AddHours(4), Guid.NewGuid(), now);

        evt.Publish(now.AddMinutes(1));

        evt.Status.Should().Be(EventStatus.Published);
        evt.UpdatedAt.Should().NotBeNull();
    }

    [Fact]
    public void Publish_from_Published_throws_DomainException()
    {
        var now = DateTime.UtcNow;
        var evt = Event.Create("Concert", "Desc", now.AddDays(10), now.AddDays(10).AddHours(4), Guid.NewGuid(), now);
        evt.Publish(now.AddMinutes(1));

        var act = () => evt.Publish(now.AddMinutes(2));

        act.Should().Throw<DomainException>().WithMessage("*draft*");
    }

    [Fact]
    public void Cancel_from_Published_changes_status_to_Cancelled()
    {
        var now = DateTime.UtcNow;
        var evt = Event.Create("Concert", "Desc", now.AddDays(10), now.AddDays(10).AddHours(4), Guid.NewGuid(), now);
        evt.Publish(now.AddMinutes(1));

        evt.Cancel(now.AddMinutes(2));

        evt.Status.Should().Be(EventStatus.Cancelled);
    }

    [Fact]
    public void Cancel_from_Draft_throws_DomainException()
    {
        var now = DateTime.UtcNow;
        var evt = Event.Create("Concert", "Desc", now.AddDays(10), now.AddDays(10).AddHours(4), Guid.NewGuid(), now);

        var act = () => evt.Cancel(now.AddMinutes(1));

        act.Should().Throw<DomainException>().WithMessage("*published*");
    }

    [Fact]
    public void UpdateDetails_from_Draft_updates_fields()
    {
        var now = DateTime.UtcNow;
        var evt = Event.Create("Old Title", "Old Desc", now.AddDays(10), now.AddDays(10).AddHours(4), Guid.NewGuid(), now);
        var newStart = now.AddDays(20);
        var newEnd = newStart.AddHours(3);

        evt.UpdateDetails("New Title", "New Desc", newStart, newEnd, now.AddMinutes(1));

        evt.Title.Should().Be("New Title");
        evt.Description.Should().Be("New Desc");
        evt.StartsAt.Should().Be(newStart);
        evt.EndsAt.Should().Be(newEnd);
    }

    [Fact]
    public void UpdateDetails_from_Published_throws_DomainException()
    {
        var now = DateTime.UtcNow;
        var evt = Event.Create("Concert", "Desc", now.AddDays(10), now.AddDays(10).AddHours(4), Guid.NewGuid(), now);
        evt.Publish(now.AddMinutes(1));

        var act = () => evt.UpdateDetails("New", "New", now.AddDays(20), now.AddDays(20).AddHours(4), now.AddMinutes(2));

        act.Should().Throw<DomainException>().WithMessage("*draft*");
    }

    [Fact]
    public void UpdateDetails_with_past_StartsAt_throws_DomainException()
    {
        var now = DateTime.UtcNow;
        var evt = Event.Create("Concert", "Desc", now.AddDays(10), now.AddDays(10).AddHours(4), Guid.NewGuid(), now);

        var act = () => evt.UpdateDetails("New", "New", now.AddDays(-1), now.AddDays(10), now.AddMinutes(1));

        act.Should().Throw<DomainException>().WithMessage("*future*");
    }
}
