using EventTicketHub.Application.Events.Queries;
using FluentAssertions;
using FluentValidation.TestHelper;

namespace EventTicketHub.Application.Tests.Events;

public sealed class GetEventsListQueryValidatorTests
{
    private readonly GetEventsListQueryValidator _validator = new();

    [Fact]
    public void Valid_query_passes_validation()
    {
        var query = new GetEventsListQuery(null, null, null, 1, 20);
        var result = _validator.TestValidate(query);
        result.IsValid.Should().BeTrue();
    }

    [Fact]
    public void Page_zero_fails_validation()
    {
        var query = new GetEventsListQuery(null, null, null, 0, 20);
        var result = _validator.TestValidate(query);
        result.ShouldHaveValidationErrorFor(x => x.Page);
    }

    [Fact]
    public void PageSize_zero_fails_validation()
    {
        var query = new GetEventsListQuery(null, null, null, 1, 0);
        var result = _validator.TestValidate(query);
        result.ShouldHaveValidationErrorFor(x => x.PageSize);
    }

    [Fact]
    public void DateTo_before_DateFrom_fails_validation()
    {
        var dateFrom = new DateTime(2026, 6, 1, 0, 0, 0, DateTimeKind.Utc);
        var dateTo = new DateTime(2026, 5, 1, 0, 0, 0, DateTimeKind.Utc);
        var query = new GetEventsListQuery(null, dateFrom, dateTo, 1, 20);
        var result = _validator.TestValidate(query);
        result.ShouldHaveValidationErrorFor(x => x.DateTo);
    }
}
