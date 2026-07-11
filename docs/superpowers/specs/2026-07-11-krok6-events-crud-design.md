# Krok 6: Pełen CRUD dla Events — Design

**Data:** 2026-07-11  
**Zakres:** EventTicketHub.Application + Infrastructure + Api  
**Powiązany krok planu:** Krok 6 z IMPLEMENTATION_PLAN.md

---

## Kontekst

Domain `Event` ma już zaimplementowane metody `Publish()`, `Cancel()`, `UpdateDetails()`.  
Istnieje `CreateEventCommand` + handler + validator jako wzorzec do naśladowania.  
`EventsController` ma działający `POST /api/events` i stub `GET /api/events/{id}` zwracający 404.  
`IEventRepository` ma `GetByIdAsync`, `GetPublishedAsync`, `AddAsync`, `Update`.

---

## Decyzje projektowe

| Pytanie | Decyzja | Uzasadnienie |
|---|---|---|
| Struktura plików | Flat (jak `CreateEventCommand`) | Spójność z istniejącym kodem |
| Rozszerzenie repozytorium | Dodać `GetPagedAsync(filters)` | Jeden elastyczny method zamiast wielu specjalizowanych |
| AvailableSeatsCount przed Krokiem 7 | `CountAsync` na `EventSeat` (zwraca 0) | Stabilny kontrakt DTO, brak zmian w Kroku 7 |
| Paginacja | Offset (`page`, `pageSize`, `totalCount`) | Standard, intuicyjny w Swagger |

---

## Application Layer

### Nowe Commands w `Events/Commands/`

**UpdateEventCommand**
- `sealed record UpdateEventCommand(Guid Id, string Title, string Description, DateTime StartsAt, DateTime EndsAt) : IRequest<Unit>`
- Handler: `GetByIdAsync` → `NotFoundException` jeśli brak → `event.UpdateDetails(...)` → `Update` → `SaveChanges`
- Validator: tytuł niepusty, `EndsAt > StartsAt`, daty w przyszłości

**PublishEventCommand**
- `sealed record PublishEventCommand(Guid Id) : IRequest<Unit>`
- Handler: `GetByIdAsync` → `NotFoundException` → `event.Publish(utcNow)` → `Update` → `SaveChanges`
- Brak osobnego validatora (walidacja domenowa wyrzuca `DomainException` → 422)

**CancelEventCommand**
- `sealed record CancelEventCommand(Guid Id) : IRequest<Unit>`
- Handler: `GetByIdAsync` → `NotFoundException` → `event.Cancel(utcNow)` → `Update` → `SaveChanges`
- Brak osobnego validatora (walidacja domenowa)

### Nowe Queries w `Events/Queries/`

**GetEventByIdQuery**
- `sealed record GetEventByIdQuery(Guid Id) : IRequest<EventDetailsDto>`
- Handler: `GetByIdAsync` → `NotFoundException` → `CountAsync` na `EventSeat` dla `AvailableSeatsCount` → mapowanie
- Wstrzykuje `IEventRepository` + `EventTicketHubDbContext` (bezpośrednio dla COUNT query)

**GetEventsListQuery**
- `sealed record GetEventsListQuery(EventStatus? Status, DateTime? DateFrom, DateTime? DateTo, int Page, int PageSize) : IRequest<PagedResult<EventListItemDto>>`
- Page default = 1, PageSize default = 20
- Handler: `GetPagedAsync(filters)` → mapowanie

### Nowe DTOs w `Events/Dtos/`

```csharp
public sealed record EventDetailsDto(
    Guid Id, string Title, string Description,
    DateTime StartsAt, DateTime EndsAt,
    Guid VenueId, string Status,
    int AvailableSeatsCount, DateTime CreatedAt);

public sealed record EventListItemDto(
    Guid Id, string Title,
    DateTime StartsAt, DateTime EndsAt,
    string Status, int AvailableSeatsCount);

public sealed record PagedResult<T>(
    IReadOnlyList<T> Items, int Page, int PageSize,
    int TotalCount, int TotalPages);
```

### Zmiany w `IEventRepository`

Dodać metodę:
```csharp
Task<(IReadOnlyList<Event> Items, int TotalCount)> GetPagedAsync(
    EventStatus? status, DateTime? dateFrom, DateTime? dateTo,
    int page, int pageSize, CancellationToken cancellationToken = default);
```

---

## Infrastructure Layer

### EventRepository — nowa metoda `GetPagedAsync`

```
IQueryable<Event> query = _dbContext.Events.AsNoTracking();
if (status.HasValue)   query = query.Where(e => e.Status == status);
if (dateFrom.HasValue) query = query.Where(e => e.StartsAt >= dateFrom);
if (dateTo.HasValue)   query = query.Where(e => e.StartsAt <= dateTo);
int total = await query.CountAsync(ct);
var items = await query.OrderBy(e => e.StartsAt).Skip((page-1)*pageSize).Take(pageSize).ToListAsync(ct);
return (items, total);
```

---

## API Layer

### EventsController — nowe endpointy

| Metoda | Route | Request | Success | Errors |
|---|---|---|---|---|
| `GET` | `/api/events` | query params: status?, dateFrom?, dateTo?, page=1, pageSize=20 | `200 PagedResult<EventListItemDto>` | — |
| `GET` | `/api/events/{id}` | — | `200 EventDetailsDto` | `404` |
| `PUT` | `/api/events/{id}` | `UpdateEventRequest` body | `204 NoContent` | `400`, `404`, `422` |
| `POST` | `/api/events/{id}/publish` | — | `204 NoContent` | `404`, `422` |
| `POST` | `/api/events/{id}/cancel` | — | `204 NoContent` | `404`, `422` |

`422` pochodzi z `DomainException` obsługiwanej przez istniejący `GlobalExceptionMiddleware` — brak zmian w middleware.

---

## Testy

### EventTicketHub.Application.Tests (nowe pliki)

| Plik | Scenariusze |
|---|---|
| `UpdateEventCommandHandlerTests` | Happy path; event nie istnieje → NotFoundException |
| `PublishEventCommandHandlerTests` | Happy path; event nie istnieje → NotFoundException |
| `CancelEventCommandHandlerTests` | Happy path; event nie istnieje → NotFoundException |
| `GetEventByIdQueryHandlerTests` | Happy path; brak eventu → NotFoundException |

### EventTicketHub.Domain.Tests (rozszerzenie `EventTests.cs`)

| Test | Oczekiwany wynik |
|---|---|
| `Publish_from_Draft_changes_status_to_Published` | `EventStatus.Published` |
| `Publish_from_Published_throws_DomainException` | `DomainException` |
| `Cancel_from_Published_changes_status_to_Cancelled` | `EventStatus.Cancelled` |
| `Cancel_from_Draft_throws_DomainException` | `DomainException` |
| `UpdateDetails_from_Draft_updates_fields` | pola zaktualizowane |
| `UpdateDetails_from_Published_throws_DomainException` | `DomainException` |

**Minimalny próg: 10 nowych testów, wszystkie zielone.**

---

## Kryterium akceptacji (z IMPLEMENTATION_PLAN.md)

- `dotnet test` zielony (minimum 10 nowych testów)
- W Swagger widać 5 endpointów dla Events
- Manualny test: utwórz event → opublikuj → pobierz przez GET — działa
