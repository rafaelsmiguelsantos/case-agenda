# Getting started

*English · [Português](pt-BR/primeiros-passos.md)*

Two ways to run it: directly on the machine, or with Docker. Nothing else has
to be installed — the database is a SQLite file the API creates on first run,
and messaging is off by default.

## Requirements

| | Version | Check |
| --- | --- | --- |
| .NET SDK | 10.0 (the solution targets `net10.0`) | `dotnet --version` |
| Node.js | 20 or newer | `node --version` |
| Docker | optional, for the container route | `docker --version` |

---

## Run it locally

Two terminals. The API first:

```powershell
dotnet run --project backend/src/Agenda.Api
```

It listens on <http://localhost:5062>, creates `agenda.db` next to itself,
applies the migration and seeds the demo data. Then the SPA:

```powershell
npm install --prefix frontend
```

```powershell
npm run dev --prefix frontend
```

Open <http://localhost:5173> and sign in with the seeded account:

```
demo@agenda.dev / agenda123
```

The Vite dev server proxies `/api` to the API, so the browser only ever talks
to one origin and CORS never comes up in development.

| What | Where |
| --- | --- |
| SPA | <http://localhost:5173> |
| API | <http://localhost:5062> |
| Swagger UI | <http://localhost:5062/swagger> |
| Health | <http://localhost:5062/health> |

---

## Run it with Docker

```powershell
docker compose up --build
```

| What | Where |
| --- | --- |
| SPA (nginx, proxies `/api`) | <http://localhost:8080> |
| API | <http://localhost:5062> |
| RabbitMQ management UI | <http://localhost:15672> (`agenda` / `agenda`) |

The compose file turns messaging **on**, so this is the way to see the domain
events actually published: open the management UI, bind a queue to the
`agenda.events` topic exchange with routing key `agenda.contact.*`, then add or
star a contact.

The SQLite file lives in the named volume `agenda-data`, so data survives
`docker compose down`. To start clean:

```powershell
docker compose down -v
```

---

## Tests

```powershell
dotnet test Agenda.slnx
```

```powershell
npm test --prefix frontend
```

163 backend tests, 67 frontend tests. See [testing.md](testing.md).

---

## Configuration

Everything is overridable by environment variable, using `__` for nesting.

| Key | Default | Meaning |
| --- | --- | --- |
| `ConnectionStrings__Agenda` | `Data Source=agenda.db` | the SQLite database |
| `Database__SeedDemoData` | `true` | create the demo account and six contacts |
| `Jwt__SigningKey` | a development-only key | **replace this outside development** |
| `Jwt__Issuer` / `Jwt__Audience` | `agenda-api` | token validation |
| `Jwt__LifetimeMinutes` | `480` | |
| `RabbitMq__Enabled` | `false` | when false, a null publisher is used |
| `RabbitMq__HostName` | `localhost` | |
| `Cors__AllowedOrigins__0` | `http://localhost:5173` | the SPA origin |

The signing key in `appsettings.json` is a development placeholder and is
labelled as one in the file. It is not a secret and must not be used anywhere
real — the compose file overrides it, and a deployment should supply its own.

---

## Starting the database over

```powershell
Remove-Item backend/src/Agenda.Api/agenda.db -ErrorAction SilentlyContinue
```

It is recreated and reseeded on the next start. To add a migration after a
model change:

```powershell
dotnet tool restore
```

```powershell
dotnet ef migrations add <Name> --project backend/src/Agenda.Infrastructure --startup-project backend/src/Agenda.Api
```

---

## Where to look next

| Question | Document |
| --- | --- |
| What are the rules, exactly? | [business-rules.md](business-rules.md) |
| How is it put together? | [architecture.md](architecture.md) + [diagrams/](diagrams/) |
| What does the API accept? | [api.md](api.md) |
| How is the UI organised? | [frontend.md](frontend.md) |
| What is tested, and how? | [testing.md](testing.md) |
| Why these choices? | [decisions.md](decisions.md) |
