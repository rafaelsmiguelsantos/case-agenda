# Architecture drawings

*English · [Português](../pt-BR/diagramas.md)*

| File | What it shows | How to view |
| --- | --- | --- |
| [hexagon.svg](hexagon.svg) | The ports and adapters view: driving adapters, the core, driven adapters | any browser or image viewer |
| [layers.mmd](layers.mmd) | The clean architecture rings and the project references between them | Mermaid |
| [write-path.mmd](write-path.mmd) | Sequence of a `POST /api/contacts`, from the SPA to the broker | Mermaid |
| [read-path.mmd](read-path.mmd) | Sequence of a `GET /api/contacts`, the Dapper read side | Mermaid |
| [data-model.mmd](data-model.mmd) | The relational model actually created by the migration | Mermaid |
| [deployment.mmd](deployment.mmd) | Containers and ports as `docker compose` brings them up | Mermaid |
| [contact-lifecycle.mmd](contact-lifecycle.mmd) | The state machine behind BR-10 (logical deletion and restore) | Mermaid |

`hexagon.svg` is plain SVG with no external references, so it renders anywhere —
it is the one drawing that needs no tooling at all.

The `.mmd` files are [Mermaid](https://mermaid.js.org). GitHub, GitLab, VS Code
(with the Markdown Preview Mermaid extension) and the
[live editor](https://mermaid.live) all render them. To export them as images:

```powershell
npx -y @mermaid-js/mermaid-cli -i docs/diagrams/layers.mmd -o docs/diagrams/layers.svg
```

Each diagram is also embedded in [architecture.md](../architecture.md) or in the
document it belongs to, so the prose and the picture stay together.
