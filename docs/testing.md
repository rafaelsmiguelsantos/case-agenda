# Testing

*English · [Português](pt-BR/testes.md)*

```
backend   163 tests   dotnet test
frontend    67 tests   npm test
```

Nothing is mocked that does not have to be. The suite is fast enough
(a few seconds end to end) that it is worth running on every save.

---

## The shape of the suite

| Project | Count | What it proves | What it uses |
| --- | --- | --- | --- |
| `Agenda.Domain.Tests` | 87 | the business rules, in isolation | nothing — no DI, no database |
| `Agenda.Application.Tests` | 51 | the use cases orchestrate correctly | in-memory fakes + NSubstitute |
| `Agenda.Api.IntegrationTests` | 25 | the real application over real HTTP | `WebApplicationFactory` + SQLite in memory |
| `frontend` (Vitest) | 60 | components, stores, services, composables | jsdom + `@vue/test-utils` |

The pyramid is deliberate: the rules are tested where they live, so a rule gets
one cheap, exhaustive test — and the slow tests are spent on the wiring that
unit tests cannot see.

---

## Domain tests

Pure, parameterised and boring, which is the point:

```csharp
[Theory]
[InlineData("+55 (11) 98765-4321", "11987654321", PhoneLineType.Mobile)]
[InlineData("11 3030-4040", "1130304040", PhoneLineType.Landline)]
public void Accepts_any_human_format(string input, string digits, PhoneLineType type)
```

Time is injected, never read: every rule that depends on "now" takes the
instant as an argument, so `AgeOn`, the future-birth-date rule and the 30 day
restore window are tested at fixed dates rather than at whatever today is.

### Architecture tests

`ArchitectureTests` is in the suite because a layering rule that is only in a
document rots. It reads the compiled assembly's references and asserts that
`Agenda.Domain` references **no** `Agenda.*` assembly and none of EF Core,
ASP.NET Core, Dapper, RabbitMQ, AutoMapper, FluentValidation, MediatR or
`System.IdentityModel`. The application-level copy asserts the same about
`Agenda.Infrastructure`. Adding the wrong `using` turns red immediately.

---

## Application tests

Handlers are exercised against hand written fakes rather than a mocking
framework wherever state matters — `FakeClock`, `FakeCurrentUser` and an
in-memory contact repository. `NSubstitute` is used only where a test needs to
assert that a call happened at all (for example that `IEventPublisher` was
reached after a commit).

`TestMapper.Create(IClock)` builds the real AutoMapper configuration, so a
broken profile fails here instead of at runtime; `MappingConfigurationTests`
also runs AutoMapper's own `AssertConfigurationIsValid()`.

`ValidationBehaviorTests` covers the pipeline itself: that every validator for a
request runs, that all the failures come back together in one
`InputValidationException`, and that a valid request reaches the handler
untouched.

---

## Integration tests

`AgendaApiFactory` boots the **real** `Program` — the real DI container, the
real middleware, the real controllers, the real EF Core and Dapper adapters.
Only two things change, and both through configuration rather than by replacing
services:

```csharp
"ConnectionStrings:Agenda" = $"Data Source=agenda-tests-{Guid.NewGuid()};Mode=Memory;Cache=Shared"
"Database:SeedDemoData"    = "false"
```

A keep-alive `SqliteConnection` is held open for the lifetime of the fixture,
because a shared-cache in-memory SQLite database exists exactly as long as one
connection is open. Each test class gets its own database name, so the classes
cannot see each other's rows.

This is only possible because the composition root resolves configuration
lazily. The first attempt replaced services and fought the container; making
`AddInfrastructure`, `AddJwtAuthentication` and `AddSpaCors` resolve their
options from the container instead fixed thirteen failing tests **and** left
the production wiring better than it was.

`CreateOwnerClientAsync` registers a fresh account and returns an `HttpClient`
with its bearer token already attached, which is what makes the ownership tests
(BR-11) cheap to write:

```csharp
var ana = await Factory.CreateOwnerClientAsync();
var bruno = await Factory.CreateOwnerClientAsync();
// Bruno gets 404 for Ana's contact — not 403.
```

`ApiSurfaceTests` guards the contract itself: that `/` redirects to Swagger,
that the OpenAPI document is served, that the health endpoints answer, and that
an anonymous call to a protected route is 401.

---

## Frontend tests

Vitest with jsdom. `src/tests/setup.ts` polyfills `matchMedia` and
`ResizeObserver`, which PrimeVue's overlays and the reduced-motion check need
and jsdom does not provide.

What is covered:

| Area | Examples |
| --- | --- |
| Services | `httpClient` turning an axios error into one `ApiFailure`, including 422 field errors |
| Stores | the contacts store's paging, filter and optimistic favourite toggle; the auth store's token lifecycle |
| Components | `ContactCard` rendering a contact with and without a birth date, `ContactForm`'s mirror of BR-01…BR-08, `FavoriteToggle` disabled at quota |
| Composables | `useFormatting` date and phone output, `useTilt`'s transform and its reduced-motion opt-out |

Three of these exist because they caught real bugs:

- `ContactCard.spec.ts` asserts that a contact with no birth date renders no
  age line at all. It was written after the UI showed `— · undefined years old`:
  the API was omitting null fields, so `birthDate` arrived as `undefined`
  instead of `null`.
- `useFormatting.spec.ts` asserts that `1991-04-12` formats as the 12th. It was
  written after birthdays shifted a day: the date was parsed as
  `1991-04-12T00:00:00Z` and then rendered in UTC-3. A calendar date is not an
  instant.
- `TiltCard.spec.ts` asserts that the plate freezes while the pointer is down
  and that the wrapper carrying the controls stays off its own Z plane. It was
  written after every button on a 3D card stopped answering the mouse in
  Chrome: under a perspective, an element pushed along Z is painted away from
  its layout box, so a press and its release landed on different elements and
  the click was never delivered. jsdom has no hit testing, so the spec pins the
  rule that was broken rather than the symptom.

---

## Running them

```powershell
dotnet test Agenda.slnx
```

```powershell
dotnet test backend/tests/Agenda.Domain.Tests
```

```powershell
npm test --prefix frontend
```

```powershell
npm run test:coverage --prefix frontend
```

```powershell
npm run typecheck --prefix frontend
```
