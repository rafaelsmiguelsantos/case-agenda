# Agenda

> Versão em português. O original é [README.md](README.md). O código, os testes
> e as mensagens da API estão em inglês; a documentação existe nos dois idiomas.

Uma agenda de contatos — nome, e-mail e telefone — construída para o case
técnico de .NET + Vue. Backend em **.NET 10** com arquitetura limpa/hexagonal e
CQRS, frontend em **Vue 3 + PrimeVue** com interface 3D em CSS, dezessete
regras de negócio documentadas, 230 testes.

```
Agenda.Domain          as regras. Zero referências de pacote, zero I/O.
Agenda.Application     um handler por caso de uso, CQRS, as portas.
Agenda.Infrastructure  EF Core (escritas), Dapper (leituras), JWT, PBKDF2, RabbitMQ.
Agenda.Api             controllers, Swagger, documentos de problema RFC 7807.
frontend               Vue 3 + PrimeVue 4, CSS 3D, Pinia, Vitest.
docs                   as regras, a arquitetura e os desenhos.
```

![Arquitetura hexagonal](docs/diagrams/hexagon.svg)

## Como rodar

```powershell
dotnet run --project backend/src/Agenda.Api
```

```powershell
npm install --prefix frontend; npm run dev --prefix frontend
```

<http://localhost:5173> — entre com **demo@agenda.dev** / **agenda123**. O
Swagger está em <http://localhost:5062/swagger>.

Ou a pilha inteira, RabbitMQ incluído, em <http://localhost:8080>:

```powershell
docker compose up --build
```

Instruções completas e cada chave de configuração:
[docs/pt-BR/primeiros-passos.md](docs/pt-BR/primeiros-passos.md).

## Como testar

```powershell
dotnet test Agenda.slnx
```

```powershell
npm test --prefix frontend
```

163 testes de backend (domínio, aplicação e integração sobre HTTP real) e 60 de
frontend. Veja [docs/pt-BR/testes.md](docs/pt-BR/testes.md).

## O que tem aqui

| Pedido | Onde está |
| --- | --- |
| Regras de negócio e validações | 17 regras numeradas — [docs/pt-BR/regras-de-negocio.md](docs/pt-BR/regras-de-negocio.md) |
| Padrões de projeto, DI, interfaces | portas e adaptadores, repositórios, unidade de trabalho, comportamentos de pipeline — [docs/pt-BR/arquitetura.md](docs/pt-BR/arquitetura.md) |
| Entity Framework | EF Core 10 no lado de escrita, migrations, índices únicos filtrados, token de concorrência |
| Bibliotecas acessórias | Dapper (lado de leitura), AutoMapper, FluentValidation, MediatR |
| Swagger | `/swagger`, com JWT, exemplos e códigos de resposta documentados |
| Organização do código | quatro projetos de backend com uma regra de dependência garantida |
| Cobertura de testes no backend | 163 testes, testes de arquitetura inclusive |
| Forte uso de componentes | 22 componentes Vue em quatro camadas — [docs/pt-BR/frontend.md](docs/pt-BR/frontend.md) |
| CQRS | marcadores separados de comando/consulta, EF para escritas e Dapper para leituras |
| Autenticação e segurança | JWT bearer, PBKDF2-HMAC-SHA256, isolamento por dono, falhas de login opacas |
| RabbitMQ | eventos de domínio em um exchange de tópico, opcional, publicados depois do commit |
| Cobertura de testes no frontend | 60 testes com Vitest |
| Dockerfile | um por lado, mais `docker-compose.yml` com RabbitMQ |
| Arquitetura limpa + hexagonal | e `ArchitectureTests`, para que continue assim |
| Desenho de arquitetura | [docs/diagrams/](docs/diagrams/) — SVG mais seis diagramas Mermaid |
| Interface 3D com PrimeVue | palco de perspectiva compartilhada, tilt pelo ponteiro, cartões que viram, superfícies de vidro, e um fallback plano sob `prefers-reduced-motion` |

## Documentação

Comece em [docs/pt-BR/README.md](docs/pt-BR/README.md). O documento para ler é
[docs/pt-BR/arquitetura.md](docs/pt-BR/arquitetura.md); a figura para olhar é
[docs/diagrams/hexagon.svg](docs/diagrams/hexagon.svg).

## Observações

- O banco é SQLite: um arquivo, criado e migrado na primeira execução, semeado
  com uma conta de demonstração e seis contatos em desenvolvimento.
- A mensageria vem desligada, então a pilha roda sem broker instalado. O arquivo
  de compose a liga.
- A chave de assinatura JWT no `appsettings.json` é um valor de desenvolvimento
  rotulado como tal, não um segredo. Um ambiente real precisa fornecer a sua.
- Por que cada uma dessas escolhas, e qual era a alternativa:
  [docs/pt-BR/decisoes.md](docs/pt-BR/decisoes.md).
