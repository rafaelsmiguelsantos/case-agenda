# Documentation

*English · [Português](pt-BR/README.md)*

| Document | Read it for |
| --- | --- |
| [getting-started.md](getting-started.md) | running the stack, locally or in Docker, and every configuration key |
| [business-rules.md](business-rules.md) | the rules themselves, BR-01 to BR-17, where each is enforced and where each is tested |
| [architecture.md](architecture.md) | the clean/hexagonal layering, CQRS, the ports and adapters inventory, the request flow |
| [diagrams/](diagrams/) | the architecture drawings — SVG and Mermaid |
| [api.md](api.md) | every endpoint, its parameters, its payloads and its failure codes |
| [frontend.md](frontend.md) | the component map and the 3D design system |
| [testing.md](testing.md) | what the 163 backend and 67 frontend tests cover, and why |
| [decisions.md](decisions.md) | the choices that had a real alternative, and the alternative |

If you only read one: [architecture.md](architecture.md). If you only look at
one picture: [diagrams/hexagon.svg](diagrams/hexagon.svg).

---

## The short version

A CRUD agenda — name, e-mail, phone — built as a hexagon so the business rules
sit in a project that references nothing at all, and enforced by seventeen
numbered rules whose identifiers travel to the client in the `code` extension
of an RFC 7807 problem document.

```
Agenda.Domain          the rules. No packages, no framework, no I/O.
Agenda.Application     one handler per use case, CQRS, the ports.
Agenda.Infrastructure  EF Core (writes), Dapper (reads), JWT, PBKDF2, RabbitMQ.
Agenda.Api             controllers, Swagger, problem details.
frontend               Vue 3 + PrimeVue, CSS 3D.
```

The direction of every one of those arrows is asserted by a test, not by a
convention.
