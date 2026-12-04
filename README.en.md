# Agenda

*[Português](README.md) · English*

> The front page of this repository is in Portuguese; this is the English
> version of it.

A contact agenda — name, e-mail and phone — built for the .NET + Vue technical
case study. **.NET 10** backend in clean/hexagonal architecture with CQRS,
**Vue 3 + PrimeVue** frontend with a CSS 3D interface, seventeen documented
business rules, 230 tests.

```
Agenda.Domain          the rules. Zero package references, zero I/O.
Agenda.Application     one handler per use case, CQRS, the ports.
Agenda.Infrastructure  EF Core (writes), Dapper (reads), JWT, PBKDF2, RabbitMQ.
Agenda.Api             controllers, Swagger, RFC 7807 problem details.
frontend               Vue 3 + PrimeVue 4, CSS 3D, Pinia, Vitest.
docs                   the rules, the architecture and the drawings.
```

![Hexagonal architecture](docs/diagrams/hexagon.svg)

## Run it

```powershell
dotnet run --project backend/src/Agenda.Api
```

```powershell
npm install --prefix frontend; npm run dev --prefix frontend
```

<http://localhost:5173> — sign in with **demo@agenda.dev** / **agenda123**.
Swagger is at <http://localhost:5062/swagger>.

Or the whole stack, RabbitMQ included, at <http://localhost:8080>:

```powershell
docker compose up --build
```

Full instructions and every configuration key:
[docs/getting-started.md](docs/getting-started.md).

## Test it

```powershell
dotnet test Agenda.slnx
```

```powershell
npm test --prefix frontend
```

163 backend tests (domain, application, integration over real HTTP) and 67
frontend tests. See [docs/testing.md](docs/testing.md).

## What is in here

| Asked for | Where it is |
| --- | --- |
| Business rules and validations | 17 numbered rules — [docs/business-rules.md](docs/business-rules.md) |
| Design patterns, DI, interfaces | ports and adapters, repositories, unit of work, pipeline behaviours — [docs/architecture.md](docs/architecture.md) |
| Entity Framework | EF Core 10 on the write side, migrations, filtered unique indexes, concurrency token |
| Accessory libraries | Dapper (read side), AutoMapper, FluentValidation, MediatR |
| Swagger | `/swagger`, with JWT, examples and documented response codes |
| Code organisation | four backend projects with an enforced dependency rule |
| Backend test coverage | 163 tests, architecture tests included |
| Strong use of components | 22 Vue components in four layers — [docs/frontend.md](docs/frontend.md) |
| CQRS | separate command/query markers, EF for writes and Dapper for reads |
| Authentication and security | JWT bearer, PBKDF2-HMAC-SHA256, per-owner isolation, opaque login failures |
| RabbitMQ | domain events on a topic exchange, opt-in, published after the commit |
| Frontend test coverage | 67 Vitest tests |
| Dockerfile | one per side plus `docker-compose.yml` with RabbitMQ |
| Clean + hexagonal architecture | and `ArchitectureTests`, so it stays that way |
| Architecture drawing | [docs/diagrams/](docs/diagrams/) — SVG plus six Mermaid diagrams |
| 3D PrimeVue interface | shared perspective stage, pointer tilt, flipping cards, glass surfaces, and a flat fallback under `prefers-reduced-motion` |

## Documentation

Start at [docs/README.md](docs/README.md). The one document to read is
[docs/architecture.md](docs/architecture.md); the one picture is
[docs/diagrams/hexagon.svg](docs/diagrams/hexagon.svg).

## Notes

- The database is SQLite: a file, created and migrated on first run, seeded
  with a demo account and six contacts in development.
- Messaging is off by default, so the stack runs with no broker installed. The
  compose file turns it on.
- The JWT signing key in `appsettings.json` is a labelled development
  placeholder, not a secret. A deployment must supply its own.
- Why each of these choices, and what the alternative was:
  [docs/decisions.md](docs/decisions.md).
