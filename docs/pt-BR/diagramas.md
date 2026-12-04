# Desenhos de arquitetura

> Versão em português de [diagrams/README.md](../diagrams/README.md). Os
> arquivos de desenho são os mesmos e ficam em [../diagrams/](../diagrams/);
> seus rótulos estão em inglês, como o código.

| Arquivo | O que mostra | Como visualizar |
| --- | --- | --- |
| [hexagon.svg](../diagrams/hexagon.svg) | A visão de portas e adaptadores: adaptadores condutores, o núcleo, adaptadores conduzidos | qualquer navegador ou visualizador de imagem |
| [layers.mmd](../diagrams/layers.mmd) | Os anéis da arquitetura limpa e as referências entre projetos | Mermaid |
| [write-path.mmd](../diagrams/write-path.mmd) | A sequência de um `POST /api/contacts`, da SPA ao broker | Mermaid |
| [read-path.mmd](../diagrams/read-path.mmd) | A sequência de um `GET /api/contacts`, o lado de leitura com Dapper | Mermaid |
| [data-model.mmd](../diagrams/data-model.mmd) | O modelo relacional efetivamente criado pela migration | Mermaid |
| [deployment.mmd](../diagrams/deployment.mmd) | Contêineres e portas como o `docker compose` os sobe | Mermaid |
| [contact-lifecycle.mmd](../diagrams/contact-lifecycle.mmd) | A máquina de estados por trás da BR-10 (exclusão lógica e restauração) | Mermaid |

O `hexagon.svg` é SVG puro, sem nenhuma referência externa, então renderiza em
qualquer lugar — é o único desenho que não precisa de ferramenta alguma.

Os arquivos `.mmd` são [Mermaid](https://mermaid.js.org). GitHub, GitLab, o VS
Code (com a extensão Markdown Preview Mermaid) e o
[editor online](https://mermaid.live) renderizam todos eles. Para exportá-los
como imagem:

```powershell
npx -y @mermaid-js/mermaid-cli -i docs/diagrams/layers.mmd -o docs/diagrams/layers.svg
```

Cada diagrama também está embutido em [arquitetura.md](arquitetura.md) ou no
documento ao qual pertence, para que o texto e a figura andem juntos.
