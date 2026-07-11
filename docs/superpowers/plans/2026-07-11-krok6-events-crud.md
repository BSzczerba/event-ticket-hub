# Krok 6: Events CRUD Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Dodać pełen lifecycle dla Events (Update, Publish, Cancel) oraz queries (GetById, GetList z paginacją), podpiąć wszystkie endpointy w EventsController.

**Architecture:** Flat CQRS — każdy use case w osobnym pliku Command/Query + Handler (+ Validator dla commands). Mapping ręczny przez extension methods. Repository rozszerzone o `GetPagedAsync` i `GetAvailableSeatsCountAsync`. Paginacja offset-based.

**Tech Stack:** .NET 10, MediatR 12, FluentValidation 11, EF Core 10 (Npgsql), xUnit, FluentAssertions, NSubstitute

## Global Constraints

- Handlery są `internal sealed`, rejestrują się automatycznie przez `AddMediatR(cfg.RegisterServicesFromAssembly(...))`
- Tylko interfejsy z `Application/Common/Interfaces` w handlerach — nigdy konkretne klasy Infrastructure
- Brak AutoMappera — mapping przez statyczne extension methods
- Nullable reference types włączone; brak nieużywanych `using` (oba traktowane jako błędy)
- File-scoped namespaces (wymagane przez `.editorconfig`)
- Mocking: NSubstitute (`Substitute.For<T>()`) — nigdy Moq
- Walidacja domenowa rzuca `DomainException` → 422 (obsługa w istniejącym `GlobalExceptionMiddleware`)
- `IUnitOfWork` zamiast `DbContext` w handlerach
- Handlery powinny mieć <50 linii

---

## Mapa plików

| Akcja | Plik |
|---|---|
| Modify | `tests/EventTicketHub.Domain.Tests/Entities/EventTests.cs` |
| Modify | `src/EventTicketHub.Application/Common/Interfaces/IEventRepository.cs` |
| Create | `src/EventTicketHub.Application/Common/Models/PagedResult.cs` |
| Create | `src/EventTicketHub.Application/Events/Dtos/EventDetailsDto.cs` |
| Create | `src/EventTicketHub.Application/Events/Dtos/EventListItemDto.cs` |
| Create | `src/EventTicketHub.Application/Events/Dtos/EventMappingExtensions.cs` |
| Create | `src/EventTicketHub.Application/Events/Commands/UpdateEventCommand.cs` |
| Create | `src/EventTicketHub.Application/Events/Commands/UpdateEventCommandHandler.cs` |
| Create | `src/EventTicketHub.Application/Events/Commands/UpdateEventCommandValidator.cs` |
| Create | `src/EventTicketHub.Application/Events/Commands/PublishEventCommand.cs` |
| Create | `src/EventTicketHub.Application/Events/Commands/PublishEventCommandHandler.cs` |
| Create | `src/EventTicketHub.Application/Events/Commands/CancelEventCommand.cs` |
| Create | `src/EventTicketHub.Application/Events/Commands/CancelEventCommandHandler.cs` |
| Create | `src/EventTicketHub.Application/Events/Queries/GetEventByIdQuery.cs` |
| Create | `src/EventTicketHub.Application/Events/Queries/GetEventByIdQueryHandler.cs` |
| Create | `src/EventTicketHub.Application/Events/Queries/GetEventsListQuery.cs` |
| Create | `src/EventTicketHub.Application/Events/Queries/GetEventsListQueryHandler.cs` |
| Modify | `src/EventTicketHub.Infrastructure/Persistence/Repositories/EventRepository.cs` |
| Create | `tests/EventTicketHub.Application.Tests/Events/UpdateEventCommandHandlerTests.cs` |
| Create | `tests/EventTicketHub.Application.Tests/Events/PublishEventCommandHandlerTests.cs` |
| Create | `tests/EventTicketHub.Application.Tests/Events/CancelEventCommandHandlerTests.cs` |
| Create | `tests/EventTicketHub.Application.Tests/Events/GetEventByIdQueryHandlerTests.cs` |
| Create | `tests/EventTicketHub.Application.Tests/Events/GetEventsListQueryHandlerTests.cs` |
| Modify | `src/EventTicketHub.Api/Controllers/EventsController.cs` |

---

## Task 1: Domain tests — reguły statusów Event

**Files:**
- Modify: `tests/EventTicketHub.Domain.Tests/Entities/EventTests.cs`

**Interfaces:**
- Consumes: `Event.Publish(DateTime)`, `Event.Cancel(DateTime)`, `Event.UpdateDetails(...)` — już istnieją w domenie
- Produces: nic (testy tylko)

- [ ] **Step 1: Dodaj 6 testów domenowych do EventTests.cs**

Dopisz poniższe metody do istniejącej klasy `EventTests`:

```csharp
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
```

- [ ] **Step 2: Uruchom testy domenowe**

```bash
dotnet test tests/EventTicketHub.Domain.Tests
```

Oczekiwane: wszystkie 13 testów zielone (7 istniejących + 6 nowych).

- [ ] **Step 3: Commit**

```bash
git add tests/EventTicketHub.Domain.Tests/Entities/EventTests.cs
git commit -m "test(domain): add event state transition tests"
```

---

## Task 2: DTOs, PagedResult, rozszerzenie IEventRepository i implementacja w Infrastructure

**Files:**
- Modify: `src/EventTicketHub.Application/Common/Interfaces/IEventRepository.cs`
- Create: `src/EventTicketHub.Application/Common/Models/PagedResult.cs`
- Create: `src/EventTicketHub.Application/Events/Dtos/EventDetailsDto.cs`
- Create: `src/EventTicketHub.Application/Events/Dtos/EventListItemDto.cs`
- Create: `src/EventTicketHub.Application/Events/Dtos/EventMappingExtensions.cs`
- Modify: `src/EventTicketHub.Infrastructure/Persistence/Repositories/EventRepository.cs`

**Interfaces:**
- Produces: `PagedResult<T>`, `EventDetailsDto`, `EventListItemDto`, `EventMappingExtensions.ToDetailsDto()`, `EventMappingExtensions.ToListItemDto()`, `IEventRepository.GetPagedAsync(...)`, `IEventRepository.GetAvailableSeatsCountAsync(...)`

- [ ] **Step 1: Utwórz PagedResult<T>**

Utwórz plik `src/EventTicketHub.Application/Common/Models/PagedResult.cs`:

```csharp
namespace EventTicketHub.Application.Common.Models;

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
}
```

- [ ] **Step 2: Utwórz EventDetailsDto**

Utwórz plik `src/EventTicketHub.Application/Events/Dtos/EventDetailsDto.cs`:

```csharp
namespace EventTicketHub.Application.Events.Dtos;

public sealed record EventDetailsDto(
    Guid Id,
    string Title,
    string Description,
    DateTime StartsAt,
    DateTime EndsAt,
    Guid VenueId,
    string Status,
    int AvailableSeatsCount,
    DateTime CreatedAt,
    DateTime? UpdatedAt);
```

- [ ] **Step 3: Utwórz EventListItemDto**

Utwórz plik `src/EventTicketHub.Application/Events/Dtos/EventListItemDto.cs`:

```csharp
namespace EventTicketHub.Application.Events.Dtos;

public sealed record EventListItemDto(
    Guid Id,
    string Title,
    DateTime StartsAt,
    DateTime EndsAt,
    string Status);
```

- [ ] **Step 4: Utwórz EventMappingExtensions**

Utwórz plik `src/EventTicketHub.Application/Events/Dtos/EventMappingExtensions.cs`:

```csharp
using EventTicketHub.Domain.Entities;

namespace EventTicketHub.Application.Events.Dtos;

internal static class EventMappingExtensions
{
    internal static EventDetailsDto ToDetailsDto(this Event @event, int availableSeatsCount) =>
        new(@event.Id, @event.Title, @event.Description, @event.StartsAt, @event.EndsAt,
            @event.VenueId, @event.Status.ToString(), availableSeatsCount,
            @event.CreatedAt, @event.UpdatedAt);

    internal static EventListItemDto ToListItemDto(this Event @event) =>
        new(@event.Id, @event.Title, @event.StartsAt, @event.EndsAt, @event.Status.ToString());
}
```

- [ ] **Step 5: Rozszerz IEventRepository o dwie nowe metody**

Zastąp zawartość `src/EventTicketHub.Application/Common/Interfaces/IEventRepository.cs`:

```csharp
using EventTicketHub.Domain.Entities;
using EventTicketHub.Domain.Enums;

namespace EventTicketHub.Application.Common.Interfaces;

public interface IEventRepository
{
    Task<Event?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Event>> GetPublishedAsync(CancellationToken cancellationToken = default);
    Task<(IReadOnlyList<Event> Items, int TotalCount)> GetPagedAsync(
        EventStatus? status,
        DateTime? dateFrom,
        DateTime? dateTo,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default);
    Task<int> GetAvailableSeatsCountAsync(Guid eventId, CancellationToken cancellationToken = default);
    Task AddAsync(Event @event, CancellationToken cancellationToken = default);
    void Update(Event @event);
}
```

- [ ] **Step 6: Zaimplementuj nowe metody w EventRepository**

Zastąp zawartość `src/EventTicketHub.Infrastructure/Persistence/Repositories/EventRepository.cs`:

```csharp
using EventTicketHub.Application.Common.Interfaces;
using EventTicketHub.Domain.Entities;
using EventTicketHub.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace EventTicketHub.Infrastructure.Persistence.Repositories;

internal sealed class EventRepository : IEventRepository
{
    private readonly EventTicketHubDbContext _context;

    public EventRepository(EventTicketHubDbContext context)
        => _context = context;

    public async Task<Event?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _context.Events.FindAsync([id], cancellationToken);

    public async Task<IReadOnlyList<Event>> GetPublishedAsync(CancellationToken cancellationToken = default)
        => await _context.Events
            .Where(e => e.Status == EventStatus.Published)
            .ToListAsync(cancellationToken);

    public async Task<(IReadOnlyList<Event> Items, int TotalCount)> GetPagedAsync(
        EventStatus? status,
        DateTime? dateFrom,
        DateTime? dateTo,
        int page,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        var query = _context.Events.AsNoTracking();

        if (status.HasValue)
            query = query.Where(e => e.Status == status.Value);
        if (dateFrom.HasValue)
            query = query.Where(e => e.StartsAt >= dateFrom.Value);
        if (dateTo.HasValue)
            query = query.Where(e => e.StartsAt <= dateTo.Value);

        var totalCount = await query.CountAsync(cancellationToken);
        var items = await query
            .OrderBy(e => e.StartsAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return (items, totalCount);
    }

    public async Task<int> GetAvailableSeatsCountAsync(Guid eventId, CancellationToken cancellationToken = default)
        => await _context.EventSeats
            .AsNoTracking()
            .CountAsync(
                es => es.EventId == eventId && es.Status == EventSeatStatus.Available,
                cancellationToken);

    public async Task AddAsync(Event @event, CancellationToken cancellationToken = default)
        => await _context.Events.AddAsync(@event, cancellationToken);

    public void Update(Event @event)
        => _context.Events.Update(@event);
}
```

- [ ] **Step 7: Sprawdź czy build przechodzi**

```bash
dotnet build
```

Oczekiwane: Build succeeded, 0 error(s).

- [ ] **Step 8: Commit**

```bash
git add src/EventTicketHub.Application/Common/Interfaces/IEventRepository.cs
git add src/EventTicketHub.Application/Common/Models/PagedResult.cs
git add src/EventTicketHub.Application/Events/Dtos/
git add src/EventTicketHub.Infrastructure/Persistence/Repositories/EventRepository.cs
git commit -m "feat(events): add dtos, paged result and extend event repository"
```

---

## Task 3: UpdateEventCommand

**Files:**
- Create: `src/EventTicketHub.Application/Events/Commands/UpdateEventCommand.cs`
- Create: `src/EventTicketHub.Application/Events/Commands/UpdateEventCommandHandler.cs`
- Create: `src/EventTicketHub.Application/Events/Commands/UpdateEventCommandValidator.cs`
- Create: `tests/EventTicketHub.Application.Tests/Events/UpdateEventCommandHandlerTests.cs`

**Interfaces:**
- Consumes: `IEventRepository.GetByIdAsync`, `IEventRepository.Update`, `IUnitOfWork.SaveChangesAsync`, `IDateTimeProvider.UtcNow`, `Event.UpdateDetails(...)`, `NotFoundException`
- Produces: `UpdateEventCommand`, `UpdateEventCommandHandler`

- [ ] **Step 1: Napisz failing testy**

Utwórz plik `tests/EventTicketHub.Application.Tests/Events/UpdateEventCommandHandlerTests.cs`:

```csharp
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
```

- [ ] **Step 2: Uruchom testy — muszą FAIL (typy nie istnieją jeszcze)**

```bash
dotnet test tests/EventTicketHub.Application.Tests --filter "FullyQualifiedName~UpdateEventCommand"
```

Oczekiwane: Build error — `UpdateEventCommand` nie istnieje.

- [ ] **Step 3: Utwórz UpdateEventCommand**

Utwórz plik `src/EventTicketHub.Application/Events/Commands/UpdateEventCommand.cs`:

```csharp
using MediatR;

namespace EventTicketHub.Application.Events.Commands;

public sealed record UpdateEventCommand(
    Guid Id,
    string Title,
    string Description,
    DateTime StartsAt,
    DateTime EndsAt) : IRequest<Unit>;
```

- [ ] **Step 4: Utwórz UpdateEventCommandHandler**

Utwórz plik `src/EventTicketHub.Application/Events/Commands/UpdateEventCommandHandler.cs`:

```csharp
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
```

- [ ] **Step 5: Utwórz UpdateEventCommandValidator**

Utwórz plik `src/EventTicketHub.Application/Events/Commands/UpdateEventCommandValidator.cs`:

```csharp
using EventTicketHub.Application.Common.Interfaces;
using FluentValidation;

namespace EventTicketHub.Application.Events.Commands;

internal sealed class UpdateEventCommandValidator : AbstractValidator<UpdateEventCommand>
{
    public UpdateEventCommandValidator(IDateTimeProvider dateTimeProvider)
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Id is required.");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("Title is required.")
            .MaximumLength(200).WithMessage("Title must not exceed 200 characters.");

        RuleFor(x => x.Description)
            .NotEmpty().WithMessage("Description is required.")
            .MaximumLength(2000).WithMessage("Description must not exceed 2000 characters.");

        RuleFor(x => x.StartsAt)
            .GreaterThan(dateTimeProvider.UtcNow).WithMessage("Event must start in the future.");

        RuleFor(x => x.EndsAt)
            .GreaterThan(x => x.StartsAt).WithMessage("Event must end after it starts.");
    }
}
```

- [ ] **Step 6: Uruchom testy — muszą PASS**

```bash
dotnet test tests/EventTicketHub.Application.Tests --filter "FullyQualifiedName~UpdateEventCommand"
```

Oczekiwane: 2 testy zielone.

- [ ] **Step 7: Commit**

```bash
git add src/EventTicketHub.Application/Events/Commands/UpdateEventCommand.cs
git add src/EventTicketHub.Application/Events/Commands/UpdateEventCommandHandler.cs
git add src/EventTicketHub.Application/Events/Commands/UpdateEventCommandValidator.cs
git add tests/EventTicketHub.Application.Tests/Events/UpdateEventCommandHandlerTests.cs
git commit -m "feat(events): add update event command"
```

---

## Task 4: PublishEventCommand + CancelEventCommand

**Files:**
- Create: `src/EventTicketHub.Application/Events/Commands/PublishEventCommand.cs`
- Create: `src/EventTicketHub.Application/Events/Commands/PublishEventCommandHandler.cs`
- Create: `src/EventTicketHub.Application/Events/Commands/CancelEventCommand.cs`
- Create: `src/EventTicketHub.Application/Events/Commands/CancelEventCommandHandler.cs`
- Create: `tests/EventTicketHub.Application.Tests/Events/PublishEventCommandHandlerTests.cs`
- Create: `tests/EventTicketHub.Application.Tests/Events/CancelEventCommandHandlerTests.cs`

**Interfaces:**
- Consumes: `IEventRepository.GetByIdAsync`, `IEventRepository.Update`, `IUnitOfWork.SaveChangesAsync`, `IDateTimeProvider.UtcNow`, `Event.Publish(DateTime)`, `Event.Cancel(DateTime)`, `NotFoundException`
- Produces: `PublishEventCommand`, `PublishEventCommandHandler`, `CancelEventCommand`, `CancelEventCommandHandler`

- [ ] **Step 1: Napisz failing testy dla Publish**

Utwórz plik `tests/EventTicketHub.Application.Tests/Events/PublishEventCommandHandlerTests.cs`:

```csharp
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
```

- [ ] **Step 2: Napisz failing testy dla Cancel**

Utwórz plik `tests/EventTicketHub.Application.Tests/Events/CancelEventCommandHandlerTests.cs`:

```csharp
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
```

- [ ] **Step 3: Uruchom testy — muszą FAIL**

```bash
dotnet test tests/EventTicketHub.Application.Tests --filter "FullyQualifiedName~PublishEventCommand|FullyQualifiedName~CancelEventCommand"
```

Oczekiwane: Build error — typy nie istnieją.

- [ ] **Step 4: Utwórz PublishEventCommand**

Utwórz plik `src/EventTicketHub.Application/Events/Commands/PublishEventCommand.cs`:

```csharp
using MediatR;

namespace EventTicketHub.Application.Events.Commands;

public sealed record PublishEventCommand(Guid Id) : IRequest<Unit>;
```

- [ ] **Step 5: Utwórz PublishEventCommandHandler**

Utwórz plik `src/EventTicketHub.Application/Events/Commands/PublishEventCommandHandler.cs`:

```csharp
using EventTicketHub.Application.Common.Exceptions;
using EventTicketHub.Application.Common.Interfaces;
using EventTicketHub.Domain.Entities;
using MediatR;

namespace EventTicketHub.Application.Events.Commands;

internal sealed class PublishEventCommandHandler : IRequestHandler<PublishEventCommand, Unit>
{
    private readonly IEventRepository _eventRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public PublishEventCommandHandler(
        IEventRepository eventRepository,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _eventRepository = eventRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Unit> Handle(PublishEventCommand command, CancellationToken cancellationToken)
    {
        var @event = await _eventRepository.GetByIdAsync(command.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Event), command.Id);

        @event.Publish(_dateTimeProvider.UtcNow);

        _eventRepository.Update(@event);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
```

- [ ] **Step 6: Utwórz CancelEventCommand**

Utwórz plik `src/EventTicketHub.Application/Events/Commands/CancelEventCommand.cs`:

```csharp
using MediatR;

namespace EventTicketHub.Application.Events.Commands;

public sealed record CancelEventCommand(Guid Id) : IRequest<Unit>;
```

- [ ] **Step 7: Utwórz CancelEventCommandHandler**

Utwórz plik `src/EventTicketHub.Application/Events/Commands/CancelEventCommandHandler.cs`:

```csharp
using EventTicketHub.Application.Common.Exceptions;
using EventTicketHub.Application.Common.Interfaces;
using EventTicketHub.Domain.Entities;
using MediatR;

namespace EventTicketHub.Application.Events.Commands;

internal sealed class CancelEventCommandHandler : IRequestHandler<CancelEventCommand, Unit>
{
    private readonly IEventRepository _eventRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IDateTimeProvider _dateTimeProvider;

    public CancelEventCommandHandler(
        IEventRepository eventRepository,
        IUnitOfWork unitOfWork,
        IDateTimeProvider dateTimeProvider)
    {
        _eventRepository = eventRepository;
        _unitOfWork = unitOfWork;
        _dateTimeProvider = dateTimeProvider;
    }

    public async Task<Unit> Handle(CancelEventCommand command, CancellationToken cancellationToken)
    {
        var @event = await _eventRepository.GetByIdAsync(command.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Event), command.Id);

        @event.Cancel(_dateTimeProvider.UtcNow);

        _eventRepository.Update(@event);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Unit.Value;
    }
}
```

- [ ] **Step 8: Uruchom testy — muszą PASS**

```bash
dotnet test tests/EventTicketHub.Application.Tests --filter "FullyQualifiedName~PublishEventCommand|FullyQualifiedName~CancelEventCommand"
```

Oczekiwane: 4 testy zielone.

- [ ] **Step 9: Commit**

```bash
git add src/EventTicketHub.Application/Events/Commands/PublishEventCommand.cs
git add src/EventTicketHub.Application/Events/Commands/PublishEventCommandHandler.cs
git add src/EventTicketHub.Application/Events/Commands/CancelEventCommand.cs
git add src/EventTicketHub.Application/Events/Commands/CancelEventCommandHandler.cs
git add tests/EventTicketHub.Application.Tests/Events/PublishEventCommandHandlerTests.cs
git add tests/EventTicketHub.Application.Tests/Events/CancelEventCommandHandlerTests.cs
git commit -m "feat(events): add publish and cancel event commands"
```

---

## Task 5: GetEventByIdQuery

**Files:**
- Create: `src/EventTicketHub.Application/Events/Queries/GetEventByIdQuery.cs`
- Create: `src/EventTicketHub.Application/Events/Queries/GetEventByIdQueryHandler.cs`
- Create: `tests/EventTicketHub.Application.Tests/Events/GetEventByIdQueryHandlerTests.cs`

**Interfaces:**
- Consumes: `IEventRepository.GetByIdAsync`, `IEventRepository.GetAvailableSeatsCountAsync`, `NotFoundException`, `EventMappingExtensions.ToDetailsDto`, `EventDetailsDto`
- Produces: `GetEventByIdQuery`, `GetEventByIdQueryHandler`

- [ ] **Step 1: Napisz failing testy**

Utwórz plik `tests/EventTicketHub.Application.Tests/Events/GetEventByIdQueryHandlerTests.cs`:

```csharp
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
```

- [ ] **Step 2: Uruchom testy — muszą FAIL**

```bash
dotnet test tests/EventTicketHub.Application.Tests --filter "FullyQualifiedName~GetEventByIdQuery"
```

Oczekiwane: Build error — typy nie istnieją.

- [ ] **Step 3: Utwórz GetEventByIdQuery**

Utwórz plik `src/EventTicketHub.Application/Events/Queries/GetEventByIdQuery.cs`:

```csharp
using EventTicketHub.Application.Events.Dtos;
using MediatR;

namespace EventTicketHub.Application.Events.Queries;

public sealed record GetEventByIdQuery(Guid Id) : IRequest<EventDetailsDto>;
```

- [ ] **Step 4: Utwórz GetEventByIdQueryHandler**

Utwórz plik `src/EventTicketHub.Application/Events/Queries/GetEventByIdQueryHandler.cs`:

```csharp
using EventTicketHub.Application.Common.Exceptions;
using EventTicketHub.Application.Common.Interfaces;
using EventTicketHub.Application.Events.Dtos;
using EventTicketHub.Domain.Entities;
using MediatR;

namespace EventTicketHub.Application.Events.Queries;

internal sealed class GetEventByIdQueryHandler : IRequestHandler<GetEventByIdQuery, EventDetailsDto>
{
    private readonly IEventRepository _eventRepository;

    public GetEventByIdQueryHandler(IEventRepository eventRepository)
        => _eventRepository = eventRepository;

    public async Task<EventDetailsDto> Handle(GetEventByIdQuery query, CancellationToken cancellationToken)
    {
        var @event = await _eventRepository.GetByIdAsync(query.Id, cancellationToken)
            ?? throw new NotFoundException(nameof(Event), query.Id);

        var availableSeatsCount = await _eventRepository.GetAvailableSeatsCountAsync(query.Id, cancellationToken);

        return @event.ToDetailsDto(availableSeatsCount);
    }
}
```

- [ ] **Step 5: Uruchom testy — muszą PASS**

```bash
dotnet test tests/EventTicketHub.Application.Tests --filter "FullyQualifiedName~GetEventByIdQuery"
```

Oczekiwane: 2 testy zielone.

- [ ] **Step 6: Commit**

```bash
git add src/EventTicketHub.Application/Events/Queries/GetEventByIdQuery.cs
git add src/EventTicketHub.Application/Events/Queries/GetEventByIdQueryHandler.cs
git add tests/EventTicketHub.Application.Tests/Events/GetEventByIdQueryHandlerTests.cs
git commit -m "feat(events): add get event by id query"
```

---

## Task 6: GetEventsListQuery

**Files:**
- Create: `src/EventTicketHub.Application/Events/Queries/GetEventsListQuery.cs`
- Create: `src/EventTicketHub.Application/Events/Queries/GetEventsListQueryHandler.cs`
- Create: `tests/EventTicketHub.Application.Tests/Events/GetEventsListQueryHandlerTests.cs`

**Interfaces:**
- Consumes: `IEventRepository.GetPagedAsync`, `PagedResult<T>`, `EventListItemDto`, `EventMappingExtensions.ToListItemDto`
- Produces: `GetEventsListQuery`, `GetEventsListQueryHandler`

- [ ] **Step 1: Napisz failing testy**

Utwórz plik `tests/EventTicketHub.Application.Tests/Events/GetEventsListQueryHandlerTests.cs`:

```csharp
using EventTicketHub.Application.Common.Interfaces;
using EventTicketHub.Application.Events.Queries;
using EventTicketHub.Domain.Entities;
using EventTicketHub.Domain.Enums;
using FluentAssertions;
using NSubstitute;

namespace EventTicketHub.Application.Tests.Events;

public sealed class GetEventsListQueryHandlerTests
{
    private readonly IEventRepository _eventRepository = Substitute.For<IEventRepository>();
    private readonly GetEventsListQueryHandler _handler;

    private static readonly DateTime Now = new(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

    public GetEventsListQueryHandlerTests()
    {
        _handler = new GetEventsListQueryHandler(_eventRepository);
    }

    [Fact]
    public async Task Handle_returns_paged_result_with_correct_metadata()
    {
        var events = new List<Event>
        {
            Event.Create("Concert A", "Desc", Now.AddDays(10), Now.AddDays(10).AddHours(4), Guid.NewGuid(), Now.AddDays(-1)),
            Event.Create("Concert B", "Desc", Now.AddDays(11), Now.AddDays(11).AddHours(4), Guid.NewGuid(), Now.AddDays(-1)),
        };
        _eventRepository
            .GetPagedAsync(null, null, null, 1, 20, Arg.Any<CancellationToken>())
            .Returns((events, 2));

        var query = new GetEventsListQuery(null, null, null, 1, 20);
        var result = await _handler.Handle(query, CancellationToken.None);

        result.Items.Should().HaveCount(2);
        result.TotalCount.Should().Be(2);
        result.Page.Should().Be(1);
        result.PageSize.Should().Be(20);
        result.TotalPages.Should().Be(1);
    }

    [Fact]
    public async Task Handle_with_status_filter_passes_filter_to_repository()
    {
        _eventRepository
            .GetPagedAsync(EventStatus.Published, null, null, 1, 20, Arg.Any<CancellationToken>())
            .Returns((new List<Event>(), 0));

        var query = new GetEventsListQuery(EventStatus.Published, null, null, 1, 20);
        await _handler.Handle(query, CancellationToken.None);

        await _eventRepository.Received(1).GetPagedAsync(
            EventStatus.Published, null, null, 1, 20, Arg.Any<CancellationToken>());
    }
}
```

- [ ] **Step 2: Uruchom testy — muszą FAIL**

```bash
dotnet test tests/EventTicketHub.Application.Tests --filter "FullyQualifiedName~GetEventsListQuery"
```

Oczekiwane: Build error — typy nie istnieją.

- [ ] **Step 3: Utwórz GetEventsListQuery**

Utwórz plik `src/EventTicketHub.Application/Events/Queries/GetEventsListQuery.cs`:

```csharp
using EventTicketHub.Application.Common.Models;
using EventTicketHub.Application.Events.Dtos;
using EventTicketHub.Domain.Enums;
using MediatR;

namespace EventTicketHub.Application.Events.Queries;

public sealed record GetEventsListQuery(
    EventStatus? Status,
    DateTime? DateFrom,
    DateTime? DateTo,
    int Page,
    int PageSize) : IRequest<PagedResult<EventListItemDto>>;
```

- [ ] **Step 4: Utwórz GetEventsListQueryHandler**

Utwórz plik `src/EventTicketHub.Application/Events/Queries/GetEventsListQueryHandler.cs`:

```csharp
using EventTicketHub.Application.Common.Interfaces;
using EventTicketHub.Application.Common.Models;
using EventTicketHub.Application.Events.Dtos;
using MediatR;

namespace EventTicketHub.Application.Events.Queries;

internal sealed class GetEventsListQueryHandler : IRequestHandler<GetEventsListQuery, PagedResult<EventListItemDto>>
{
    private readonly IEventRepository _eventRepository;

    public GetEventsListQueryHandler(IEventRepository eventRepository)
        => _eventRepository = eventRepository;

    public async Task<PagedResult<EventListItemDto>> Handle(GetEventsListQuery query, CancellationToken cancellationToken)
    {
        var (items, totalCount) = await _eventRepository.GetPagedAsync(
            query.Status,
            query.DateFrom,
            query.DateTo,
            query.Page,
            query.PageSize,
            cancellationToken);

        var dtos = items.Select(e => e.ToListItemDto()).ToList();

        return new PagedResult<EventListItemDto>(dtos, query.Page, query.PageSize, totalCount);
    }
}
```

- [ ] **Step 5: Uruchom testy — muszą PASS**

```bash
dotnet test tests/EventTicketHub.Application.Tests --filter "FullyQualifiedName~GetEventsListQuery"
```

Oczekiwane: 2 testy zielone.

- [ ] **Step 6: Uruchom wszystkie testy aplikacji**

```bash
dotnet test tests/EventTicketHub.Application.Tests
```

Oczekiwane: wszystkie testy zielone (minimum 15: 4 istniejące + 2+2+2+2+2 nowe = 15).

- [ ] **Step 7: Commit**

```bash
git add src/EventTicketHub.Application/Events/Queries/GetEventsListQuery.cs
git add src/EventTicketHub.Application/Events/Queries/GetEventsListQueryHandler.cs
git add tests/EventTicketHub.Application.Tests/Events/GetEventsListQueryHandlerTests.cs
git commit -m "feat(events): add get events list query with pagination"
```

---

## Task 7: EventsController — podpięcie wszystkich endpointów

**Files:**
- Modify: `src/EventTicketHub.Api/Controllers/EventsController.cs`

**Interfaces:**
- Consumes: `UpdateEventCommand`, `PublishEventCommand`, `CancelEventCommand`, `GetEventByIdQuery`, `GetEventsListQuery`, `EventDetailsDto`, `EventListItemDto`, `PagedResult<T>`
- Produces: 5 endpointów REST

- [ ] **Step 1: Zastąp zawartość EventsController.cs**

```csharp
using EventTicketHub.Application.Events.Commands;
using EventTicketHub.Application.Events.Dtos;
using EventTicketHub.Application.Events.Queries;
using EventTicketHub.Domain.Enums;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using EventTicketHub.Application.Common.Models;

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

    [HttpGet]
    [ProducesResponseType(typeof(PagedResult<EventListItemDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> GetList(
        [FromQuery] EventStatus? status,
        [FromQuery] DateTime? dateFrom,
        [FromQuery] DateTime? dateTo,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken ct = default)
    {
        var query = new GetEventsListQuery(status, dateFrom, dateTo, page, pageSize);
        var result = await mediator.Send(query, ct);
        return Ok(result);
    }

    [HttpGet("{id:guid}")]
    [ProducesResponseType(typeof(EventDetailsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken ct)
    {
        var dto = await mediator.Send(new GetEventByIdQuery(id), ct);
        return Ok(dto);
    }

    [HttpPut("{id:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Update(Guid id, [FromBody] UpdateEventRequest request, CancellationToken ct)
    {
        await mediator.Send(
            new UpdateEventCommand(id, request.Title, request.Description, request.StartsAt, request.EndsAt),
            ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/publish")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Publish(Guid id, CancellationToken ct)
    {
        await mediator.Send(new PublishEventCommand(id), ct);
        return NoContent();
    }

    [HttpPost("{id:guid}/cancel")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status422UnprocessableEntity)]
    public async Task<IActionResult> Cancel(Guid id, CancellationToken ct)
    {
        await mediator.Send(new CancelEventCommand(id), ct);
        return NoContent();
    }
}

public sealed record CreateEventRequest(
    string Title,
    string Description,
    DateTime StartsAt,
    DateTime EndsAt,
    Guid VenueId);

public sealed record UpdateEventRequest(
    string Title,
    string Description,
    DateTime StartsAt,
    DateTime EndsAt);
```

- [ ] **Step 2: Uruchom pełny build i wszystkie testy**

```bash
dotnet build
dotnet test
```

Oczekiwane: Build succeeded. Minimum 23 testy zielone (13 domenowych + minimum 10 aplikacyjnych).

- [ ] **Step 3: Commit**

```bash
git add src/EventTicketHub.Api/Controllers/EventsController.cs
git commit -m "feat(events): add full crud endpoints to events controller"
```

---

## Weryfikacja końcowa

- [ ] Uruchom `docker compose up --build` (wymaga `.env` z wartościami z `.env.example`)
- [ ] Otwórz Scalar UI na `http://localhost:5000/scalar` — widać 6 endpointów Events
- [ ] Manualny test przez Scalar:
  1. `POST /api/events` → 201 z `id`
  2. `GET /api/events/{id}` → 200 z `status: "Draft"`
  3. `POST /api/events/{id}/publish` → 204
  4. `GET /api/events/{id}` → 200 z `status: "Published"`
  5. `GET /api/events?page=1&pageSize=20` → 200 z paginacją
  6. `POST /api/events/{id}/cancel` → 204
  7. `PUT /api/events/{id}` po publish → 422 (DomainException)
  8. `GET /api/events/00000000-0000-0000-0000-000000000000` → 404
