# Documentação (português)

> Tradução da documentação em [docs/](../README.md). O código, os testes, os
> rótulos dos diagramas e as mensagens da API seguem em inglês — isto aqui é a
> documentação, não uma segunda versão do projeto.

| Documento | Leia para |
| --- | --- |
| [primeiros-passos.md](primeiros-passos.md) | rodar a pilha, localmente ou em Docker, e cada chave de configuração |
| [regras-de-negocio.md](regras-de-negocio.md) | as regras em si, BR-01 a BR-17, onde cada uma é garantida e onde cada uma é testada |
| [arquitetura.md](arquitetura.md) | as camadas limpa/hexagonal, CQRS, o inventário de portas e adaptadores, o fluxo de uma requisição |
| [diagramas.md](diagramas.md) | os desenhos de arquitetura — SVG e Mermaid |
| [api.md](api.md) | cada endpoint, seus parâmetros, seus payloads e seus códigos de falha |
| [frontend.md](frontend.md) | o mapa de componentes e o sistema de design 3D |
| [testes.md](testes.md) | o que os 163 testes de backend e os 67 de frontend cobrem, e por quê |
| [decisoes.md](decisoes.md) | as escolhas que tinham uma alternativa real, e a alternativa |

Se for ler só um: [arquitetura.md](arquitetura.md). Se for ver só uma figura:
[hexagon.svg](../diagrams/hexagon.svg).

---

## A versão curta

Uma agenda de contatos — nome, e-mail, telefone — construída como um hexágono,
para que as regras de negócio fiquem em um projeto que não referencia nada, e
garantida por dezessete regras numeradas cujos identificadores viajam até o
cliente na extensão `code` de um documento de problema RFC 7807.

```
Agenda.Domain          as regras. Sem pacotes, sem framework, sem I/O.
Agenda.Application     um handler por caso de uso, CQRS, as portas.
Agenda.Infrastructure  EF Core (escritas), Dapper (leituras), JWT, PBKDF2, RabbitMQ.
Agenda.Api             controllers, Swagger, documentos de problema.
frontend               Vue 3 + PrimeVue, CSS 3D.
```

A direção de cada uma dessas setas é afirmada por um teste, não por uma
convenção.
