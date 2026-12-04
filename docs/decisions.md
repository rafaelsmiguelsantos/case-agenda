# Decisions

*English · [Português](pt-BR/decisoes.md)*

Why the project looks the way it does. Each entry is a choice that had a real
alternative; the alternative is named, because a decision without one is not a
decision.

---

### 1. Clean architecture **and** hexagonal, not one or the other

They answer different questions. The rings answer "which way may a dependency
point", the hexagon answers "what is on the boundary and what is behind a
port". Using both gives a layout where the domain is provably isolated and
every piece of I/O is named as an adapter.

*Alternative:* a conventional three layer solution. Rejected because the
business rules end up reachable from, and shaped by, EF Core.

### 2. The domain has no package references at all

Not "few" — none. It is the cheapest way to keep the rules honest, and it is
enforced by `ArchitectureTests` rather than by discipline.

*Cost:* no data annotations, no `[Required]`, no base class from a framework.
Invariants are written as code in constructors and factory methods, which is
more typing and better rules.

### 3. CQRS with two different data access technologies

EF Core for writes, Dapper for reads. Writes need change tracking, a
concurrency token and the unit of work; reads need exactly the columns the
screen shows, with the search and the count in one round trip. Using one tool
for both means one of the two is compromised.

*Alternative:* EF Core projections for reads. Perfectly reasonable at this
size; Dapper was chosen because the brief asked for accessory libraries and
because the read SQL is then plainly visible, which is easier to review than a
LINQ tree.

*Guard against the obvious trap:* the Dapper rows are projected through the
domain value objects before they leave the adapter, so the phone mask and the
initials have one implementation, not two.

### 4. `IClock` everywhere, `DateTimeOffset.UtcNow` nowhere

Three rules depend on the current instant (BR-07, BR-10, and age). With a clock
port they are tested at fixed dates and are deterministic; without it they are
tested by waiting.

### 5. Deletion is logical and reversible

A contact list is personal data people delete by accident. A 30 day window with
a visible recycle bin is the behaviour a user expects, and it makes the
`DeletedAtUtc` column do double duty as an audit trail.

*Cost:* every query must say `DeletedAtUtc IS NULL`. On the EF side this is a
global query filter so it cannot be forgotten; on the Dapper side it is part of
each statement, and the tests check it.

### 6. Rules get stable identifiers that reach the client

`BR-04` travels in the `code` extension of the problem document. The SPA can
then react to a *rule* — disable the star, point at a field, explain the quota —
rather than pattern matching on English prose. It also makes the
rules-to-tests table in [business-rules.md](business-rules.md) checkable.

### 7. Cross-row rules are checked twice

BR-04 and BR-05 are checked by the use case *and* backed by a filtered unique
index. The application check gives a good error, the index closes the race
where two concurrent requests both pass it. `UnitOfWork` translates the unique
violation back into the same `BR-04` the caller would otherwise have got, so
the two paths are indistinguishable from outside.

### 8. Events are published after the commit, and a failure is swallowed

A broker outage must not roll back data the user was already told was saved.
The publish is logged and the request succeeds. Messaging is also opt-in
(`RabbitMq:Enabled=false` by default) with a `NullEventPublisher` fallback, so
the whole stack runs with no broker installed.

*Cost:* at-most-once delivery. The honest fix is a transactional outbox, which
is out of scope here and is the first thing I would add for real traffic.

### 9. Configuration is resolved from the container, never read at registration time

This started as a bug fix — thirteen integration tests were failing because
`AddInfrastructure`, `AddJwtAuthentication` and `AddSpaCors` read
`IConfiguration` before `WebApplicationFactory` had appended its own sources.
Resolving through `IOptions` and the provider fixed the tests and made the
production wiring better: configuration now comes from whatever the host ended
up with, including environment variables set by a container.

### 10. SQLite

Zero install, a real relational database with real unique indexes and real
transactions, and a file that can be deleted to start over. The brief allowed
any database.

*Portability:* only `SqliteConnectionFactory` and the migration know. Moving to
PostgreSQL means a provider package, a new migration and one line in
`AddInfrastructure`.

### 11. net10.0

The only modern SDK installed on the machine is 10.0.203, and the net8/net9
targeting packs are not present. The brief asks for ".NET 6 or higher". Every
package is pinned centrally in `Directory.Packages.props`, so the whole
dependency set moves in one file.

### 12. AutoMapper 16.3.0, pinned deliberately

13.0.1 and 14.0.0 both carry high severity advisories (uncontrolled recursion,
CVE-2026-128082 / CVE-2026-128081 / CVE-2026-32933), which `dotnet build`
surfaces as NU1903. 16.3.0 is the fixed line. Worth recording, because the
natural reflex is to pin an older "known good" version, and here the older
versions are the vulnerable ones.

### 13. PrimeVue 4.5.5, not 5.x

PrimeVue 5 renders an "Invalid PrimeUI License" badge over the UI without a
licence. 4.5.5 with `@primevue/themes` 4.5.4 is MIT and complete for what this
project uses. The palette is not fought with overrides — `definePreset` is used
so PrimeVue's own tokens carry the same colours as `tokens.css`.

### 14. Client side validation duplicates the server's

On purpose, and documented as such in `ContactForm.vue`. The client copy exists
for instant feedback; the server's copy is the one that decides. They are kept
in step by sharing the limits in `AGENDA_LIMITS` and by rendering the server's
field errors whenever they arrive.

### 15. The 3D interface is CSS, not WebGL

Perspective, pointer-driven tilt, a card that flips on its Y axis, layered
depth shadows and glass surfaces — all of it is CSS transforms, which cost no
bundle size, keep the DOM accessible and degrade to a flat, perfectly usable
interface under `prefers-reduced-motion`. A WebGL scene would look impressive
and would make a contact list harder to use.
