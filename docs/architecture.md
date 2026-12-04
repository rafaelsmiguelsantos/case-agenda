# Architecture

*English · [Português](pt-BR/arquitetura.md)*

The backend is built as a **hexagon** (ports and adapters) organised in the
**clean architecture** rings. The two ideas fit together: the rings say which
way dependencies may point, the hexagon says what sits on the boundary.

> One sentence: *the business rules know nothing about HTTP, SQL or RabbitMQ,
> and everything that does is an adapter plugged into a port.*

---

## 1. The dependency rule

```mermaid
flowchart LR
    API["Agenda.Api"] --> APP["Agenda.Application"]
    INFRA["Agenda.Infrastructure"] --> APP
    APP --> DOM["Agenda.Domain"]
    API -. "composition root only" .-> INFRA
```

<small>Source: [diagrams/layers.mmd](diagrams/layers.mmd) — the annotated version.</small>

Arrows are the only compile-time references that exist. In particular:

- `Agenda.Domain` references **nothing** — not EF Core, not MediatR, not even
  `Microsoft.Extensions.*`. The csproj has no `PackageReference` at all.
- `Agenda.Application` references the domain and three small libraries
  (MediatR, FluentValidation, AutoMapper). It does **not** reference the
  infrastructure.
- `Agenda.Infrastructure` and `Agenda.Api` are the outer ring. They may know
  everything; nothing knows them.

This is not a convention we ask the reviewer to take on trust: it is asserted
by tests. `ArchitectureTests` in both test projects inspects the compiled
assembly references and fails if a forbidden one appears.

---

## 2. The hexagon

![Hexagonal architecture](diagrams/hexagon.svg)

### Driving side (left) — who calls us

| Adapter | Where | Port it drives |
| --- | --- | --- |
| REST controllers | `Agenda.Api/Controllers` | MediatR `ISender` |
| `HttpCurrentUser` | `Agenda.Api/Security` | `ICurrentUser` |

### The core

| Ring | Project | Holds |
| --- | --- | --- |
| Domain | `Agenda.Domain` | `Contact`, `User`, the value objects, the domain events, `AgendaPolicy` |
| Application | `Agenda.Application` | one handler per use case, the validators, the ports, the pipeline behaviours |

### Driven side (right) — who we call

| Port (`Agenda.Application/Ports`) | Adapter (`Agenda.Infrastructure`) |
| --- | --- |
| `IContactRepository` | `ContactRepository` (EF Core) |
| `IContactReadRepository` | `DapperContactReadRepository` (Dapper + SQL) |
| `IUserRepository` | `UserRepository` (EF Core) |
| `IUnitOfWork` | `UnitOfWork` (EF Core + event dispatch) |
| `IEventPublisher` | `RabbitMqEventPublisher` or `NullEventPublisher` |
| `IPasswordHasher` | `PasswordHasher` (PBKDF2-HMAC-SHA256) |
| `IAccessTokenIssuer` | `JwtAccessTokenIssuer` |
| `IClock` | `SystemClock` |

Two ports deserve a note:

- **`IClock`** exists so that time dependent rules (BR-07's "not in the future",
  BR-10's 30 day window) are deterministic under test. No production code calls
  `DateTimeOffset.UtcNow` directly.
- **`ICurrentUser`** is how BR-11 reaches the use cases without `HttpContext`
  ever crossing the boundary.

---

## 3. CQRS

Every use case is a command or a query, and the two sides do not share a path
to the database.

```
          ┌──────────── write side ────────────┐   ┌──── read side ────┐
Command ─►│ validator ─► handler ─► aggregate  │   │ query ─► handler  │
          │                   │                │   │          │        │
          │                   ▼                │   │          ▼        │
          │        IContactRepository (EF)     │   │  IContactReadRepo │
          │                   │                │   │     (Dapper)      │
          │                   ▼                │   │          │        │
          │     IUnitOfWork ─► SaveChanges     │   │          ▼        │
          └───────────────────┬────────────────┘   │    hand written   │
                              ▼                    │       SQL         │
                     IEventPublisher               └───────────────────┘
```

- **Writes** load the aggregate, let it decide, and save it. Change tracking,
  the concurrency token (BR-14) and the unique indexes all live on this side.
- **Reads** never materialise an aggregate. `DapperContactReadRepository`
  writes the SQL the screen needs — one statement for the page and one for the
  count, in a single round trip via `QueryMultiple`. Output is shaped by the
  read model and then projected through the domain value objects, so formatting
  rules such as the phone mask and the avatar initials have exactly one
  implementation.

The split is explicit in the type system: `ICommand<T>` and `IQuery<T>` are
separate markers over MediatR's `IRequest<T>`.

### The pipeline

Every request passes through two open behaviours before its handler:

1. `LoggingBehavior` — structured timing and outcome.
2. `ValidationBehavior` — runs every FluentValidation validator registered for
   the request and throws a single `InputValidationException` carrying all
   field errors, so handlers only ever see well formed input.

---

## 4. Where a rule is enforced

A rule lives as close to the data as it can:

| Kind of rule | Lives in | Example |
| --- | --- | --- |
| Shape of a single value | value object | BR-01, BR-02, BR-03 |
| Invariant of one aggregate | `Contact` / `User` | BR-06, BR-07, BR-08, BR-10, BR-13, BR-15 |
| Spans several rows | use case + database constraint | BR-04, BR-05, BR-09, BR-12, BR-16 |
| Concurrency | EF concurrency token | BR-14 |
| Ownership | aggregate check + SQL predicate | BR-11 |

The rules that span rows cannot be enforced inside an aggregate, because the
aggregate is the consistency boundary and it cannot see its siblings. They are
checked by the use case *and* backed by a database constraint, which closes the
race where two concurrent requests both pass the check — `UnitOfWork`
translates the resulting `DbUpdateException` back into the same `BR-04` the
caller would have got from the application level check.

---

## 5. Domain events and messaging

Aggregates raise events (`ContactCreated`, `ContactUpdated`, `ContactDeleted`,
`ContactRestored`, `ContactFavoriteChanged`). `UnitOfWork` collects them from
the change tracker, commits, and *then* hands them to `IEventPublisher`.

Publishing after the commit is deliberate: a broker outage must never roll back
data the user was already told was saved. A failed publish is logged, and the
request succeeds.

`RabbitMqEventPublisher` publishes to a durable topic exchange `agenda.events`
with the event name as the routing key, so a consumer can subscribe to
`agenda.contact.created` or to `agenda.contact.*`.

Messaging is opt-in (`RabbitMq:Enabled`). When it is off, `NullEventPublisher`
traces what would have been published, and the application layer never learns
whether a broker exists.

---

## 6. Request flow, end to end

A create, from click to response:

```
Vue form
  └─ POST /api/contacts            ContactsController
       └─ CreateContactRequest.ToCommand()
            └─ ISender.Send(command)
                 ├─ LoggingBehavior
                 ├─ ValidationBehavior ── CreateContactCommandValidator ─► 422
                 └─ CreateContactCommandHandler
                      ├─ repository.CountByOwnerAsync          (BR-12) ─► 409
                      ├─ FavoriteQuotaGuard                    (BR-09) ─► 409
                      ├─ Contact.Create(...)             (BR-01..BR-08) ─► 400
                      ├─ ContactUniquenessGuard          (BR-04, BR-05) ─► 409
                      ├─ repository.Add
                      └─ unitOfWork.SaveChangesAsync
                           ├─ EF SaveChanges  (unique index, BR-14)
                           └─ IEventPublisher ─► agenda.contact.created
                 └─ IMapper ─► ContactDto
       └─ 201 Created + Location
```

Failures take one road out: `GlobalExceptionHandler` is the only place that
knows about HTTP status codes, and it turns every domain and application
exception into a problem document carrying the rule code.

| Thrown | Status |
| --- | --- |
| `InputValidationException` | 422 with `errors` per field |
| `DomainException` | 400 with the rule code |
| `ConflictException` | 409 with the rule code |
| `NotFoundException` | 404 |
| `InvalidCredentialsException` | 401 |
| anything else | 500, logged, body says nothing useful to an attacker |

---

## 7. Configuration is resolved late

Nothing in the composition root reads `IConfiguration` eagerly at registration
time. The connection string, the JWT parameters, the CORS origins and the
messaging switch are all resolved from the container when they are first
needed.

That is what lets the integration tests boot the *real* application and point
it at an in-memory database without replacing a single service registration —
and it is the same mechanism that lets a container override anything through
environment variables.

---

## 8. The frontend

The SPA mirrors the same separation:

```
views/        screens, no business logic
components/   presentation, props in, events out
stores/       Pinia — application state and the use cases of the UI
services/     the only modules that know axios and URLs
types/        the hand written mirror of the API contract
composables/  reusable behaviour (3D tilt, formatting, rule hints)
```

`services/httpClient.ts` translates every axios failure into one `ApiFailure`
shape, so no component ever deals with a status code. `useBusinessRules`
carries the catalogue of `BR-nn` hints, which is how the UI can explain a
refusal rather than just report it.

Client side validation duplicates BR-01 to BR-08 on purpose: the copy in
`ContactForm.vue` is for instant feedback, the server's copy is the one that
decides. They are kept in step by sharing the limits (`AGENDA_LIMITS`) and by
rendering the server's field errors when they arrive.

See [frontend.md](frontend.md) for the component map and the 3D design system.

---

## 9. The drawings

| Drawing | Shows |
| --- | --- |
| [hexagon.svg](diagrams/hexagon.svg) | ports and adapters, driving and driven sides (plain SVG, no tooling needed) |
| [layers.mmd](diagrams/layers.mmd) | the clean architecture rings and the project references |
| [write-path.mmd](diagrams/write-path.mmd) | `POST /api/contacts` from the SPA to the broker |
| [read-path.mmd](diagrams/read-path.mmd) | `GET /api/contacts`, the Dapper read side |
| [contact-lifecycle.mmd](diagrams/contact-lifecycle.mmd) | the state machine behind BR-10 |
| [data-model.mmd](diagrams/data-model.mmd) | the relational model the migration creates |
| [deployment.mmd](diagrams/deployment.mmd) | containers and ports under `docker compose` |

See [diagrams/README.md](diagrams/README.md) for how to render or export them.
