# Arquitetura

> Versão em português. O original é [architecture.md](../architecture.md);
> o código e os testes continuam em inglês.

O backend é construído como um **hexágono** (portas e adaptadores) organizado
nos **anéis da arquitetura limpa**. As duas ideias se encaixam: os anéis dizem
para que lado as dependências podem apontar, o hexágono diz o que fica na
fronteira.

> Em uma frase: *as regras de negócio não sabem nada sobre HTTP, SQL ou
> RabbitMQ, e tudo que sabe é um adaptador plugado em uma porta.*

---

## 1. A regra da dependência

```mermaid
flowchart LR
    API["Agenda.Api"] --> APP["Agenda.Application"]
    INFRA["Agenda.Infrastructure"] --> APP
    APP --> DOM["Agenda.Domain"]
    API -. "apenas a raiz de composição" .-> INFRA
```

<small>Fonte: [diagrams/layers.mmd](../diagrams/layers.mmd) — a versão anotada.</small>

As setas são as únicas referências de compilação que existem. Em particular:

- `Agenda.Domain` não referencia **nada** — nem EF Core, nem MediatR, nem
  mesmo `Microsoft.Extensions.*`. O csproj não tem nenhum `PackageReference`.
- `Agenda.Application` referencia o domínio e três bibliotecas pequenas
  (MediatR, FluentValidation, AutoMapper). **Não** referencia a infraestrutura.
- `Agenda.Infrastructure` e `Agenda.Api` são o anel externo. Podem conhecer
  tudo; ninguém os conhece.

Isso não é uma convenção que pedimos ao revisor para aceitar de boa-fé: é
afirmado por testes. `ArchitectureTests`, nos dois projetos de teste, inspeciona
as referências do assembly compilado e falha se aparecer uma proibida.

---

## 2. O hexágono

![Arquitetura hexagonal](../diagrams/hexagon.svg)

### Lado condutor (à esquerda) — quem nos chama

| Adaptador | Onde | Porta que ele aciona |
| --- | --- | --- |
| Controllers REST | `Agenda.Api/Controllers` | `ISender` do MediatR |
| `HttpCurrentUser` | `Agenda.Api/Security` | `ICurrentUser` |

### O núcleo

| Anel | Projeto | Contém |
| --- | --- | --- |
| Domínio | `Agenda.Domain` | `Contact`, `User`, os objetos de valor, os eventos de domínio, `AgendaPolicy` |
| Aplicação | `Agenda.Application` | um handler por caso de uso, os validadores, as portas, os comportamentos de pipeline |

### Lado conduzido (à direita) — quem nós chamamos

| Porta (`Agenda.Application/Ports`) | Adaptador (`Agenda.Infrastructure`) |
| --- | --- |
| `IContactRepository` | `ContactRepository` (EF Core) |
| `IContactReadRepository` | `DapperContactReadRepository` (Dapper + SQL) |
| `IUserRepository` | `UserRepository` (EF Core) |
| `IUnitOfWork` | `UnitOfWork` (EF Core + despacho de eventos) |
| `IEventPublisher` | `RabbitMqEventPublisher` ou `NullEventPublisher` |
| `IPasswordHasher` | `PasswordHasher` (PBKDF2-HMAC-SHA256) |
| `IAccessTokenIssuer` | `JwtAccessTokenIssuer` |
| `IClock` | `SystemClock` |

Duas portas merecem um comentário:

- **`IClock`** existe para que as regras que dependem do tempo (o "não no
  futuro" da BR-07, a janela de 30 dias da BR-10) sejam determinísticas nos
  testes. Nenhum código de produção chama `DateTimeOffset.UtcNow` diretamente.
- **`ICurrentUser`** é como a BR-11 chega aos casos de uso sem que o
  `HttpContext` jamais atravesse a fronteira.

---

## 3. CQRS

Todo caso de uso é um comando ou uma consulta, e os dois lados não compartilham
o caminho até o banco.

```
          ┌────────── lado de escrita ─────────┐   ┌─ lado de leitura ─┐
Comando ─►│ validador ─► handler ─► agregado   │   │ consulta ─► handler│
          │                   │                │   │          │        │
          │                   ▼                │   │          ▼        │
          │        IContactRepository (EF)      │   │  IContactReadRepo │
          │                   │                │   │     (Dapper)      │
          │                   ▼                │   │          │        │
          │     IUnitOfWork ─► SaveChanges      │   │          ▼        │
          └───────────────────┬────────────────┘   │   SQL escrito à    │
                              ▼                    │       mão          │
                     IEventPublisher               └───────────────────┘
```

- **Escritas** carregam o agregado, deixam que ele decida e o salvam. O
  rastreamento de mudanças, o token de concorrência (BR-14) e os índices únicos
  vivem todos neste lado.
- **Leituras** nunca materializam um agregado. `DapperContactReadRepository`
  escreve o SQL de que a tela precisa — uma instrução para a página e uma para a
  contagem, em uma única ida ao banco via `QueryMultiple`. A saída é moldada
  pelo modelo de leitura e então projetada pelos objetos de valor do domínio, de
  modo que regras de formatação como a máscara do telefone e as iniciais do
  avatar tenham exatamente uma implementação.

A separação é explícita no sistema de tipos: `ICommand<T>` e `IQuery<T>` são
marcadores distintos sobre o `IRequest<T>` do MediatR.

### O pipeline

Toda requisição passa por dois comportamentos abertos antes do seu handler:

1. `LoggingBehavior` — tempo e desfecho, de forma estruturada.
2. `ValidationBehavior` — executa todo validador do FluentValidation registrado
   para aquela requisição e lança uma única `InputValidationException` com todos
   os erros de campo, de modo que os handlers só vejam entrada bem formada.

---

## 4. Onde cada tipo de regra é garantido

Uma regra vive o mais perto dos dados que consegue:

| Tipo de regra | Vive em | Exemplo |
| --- | --- | --- |
| Forma de um valor único | objeto de valor | BR-01, BR-02, BR-03 |
| Invariante de um agregado | `Contact` / `User` | BR-06, BR-07, BR-08, BR-10, BR-13, BR-15 |
| Abrange várias linhas | caso de uso + restrição no banco | BR-04, BR-05, BR-09, BR-12, BR-16 |
| Concorrência | token de concorrência do EF | BR-14 |
| Posse | verificação no agregado + predicado SQL | BR-11 |

As regras que abrangem várias linhas não podem ser garantidas dentro de um
agregado, porque o agregado é a fronteira de consistência e não vê seus irmãos.
Elas são verificadas pelo caso de uso *e* sustentadas por uma restrição do
banco, o que fecha a corrida em que duas requisições concorrentes passam pela
verificação — o `UnitOfWork` traduz a `DbUpdateException` resultante de volta
para a mesma `BR-04` que quem chamou teria recebido da verificação no nível da
aplicação.

---

## 5. Eventos de domínio e mensageria

Os agregados levantam eventos (`ContactCreated`, `ContactUpdated`,
`ContactDeleted`, `ContactRestored`, `ContactFavoriteChanged`). O `UnitOfWork`
os recolhe do change tracker, faz o commit e *então* os entrega ao
`IEventPublisher`.

Publicar depois do commit é deliberado: uma indisponibilidade do broker nunca
deve desfazer dados que o usuário já foi informado que foram salvos. Uma
publicação que falha é registrada em log, e a requisição é bem-sucedida.

`RabbitMqEventPublisher` publica em um exchange de tópico durável chamado
`agenda.events`, com o nome do evento como routing key, de modo que um
consumidor possa assinar `agenda.contact.created` ou `agenda.contact.*`.

A mensageria é opcional (`RabbitMq:Enabled`). Quando está desligada, o
`NullEventPublisher` apenas registra o que teria sido publicado, e a camada de
aplicação nunca fica sabendo se existe um broker.

---

## 6. O fluxo de uma requisição, de ponta a ponta

Uma criação, do clique à resposta:

```
Formulário Vue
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
                           ├─ EF SaveChanges  (índice único, BR-14)
                           └─ IEventPublisher ─► agenda.contact.created
                 └─ IMapper ─► ContactDto
       └─ 201 Created + Location
```

As falhas saem por um único caminho: o `GlobalExceptionHandler` é o único lugar
que sabe de códigos HTTP, e transforma toda exceção de domínio e de aplicação em
um documento de problema que carrega o código da regra.

| Lançada | Status |
| --- | --- |
| `InputValidationException` | 422 com `errors` por campo |
| `DomainException` | 400 com o código da regra |
| `ConflictException` | 409 com o código da regra |
| `NotFoundException` | 404 |
| `InvalidCredentialsException` | 401 |
| qualquer outra | 500, com log, e um corpo que não diz nada útil a um atacante |

---

## 7. A configuração é resolvida tarde

Nada na raiz de composição lê `IConfiguration` de forma antecipada, no momento
do registro. A connection string, os parâmetros do JWT, as origens de CORS e a
chave da mensageria são todos resolvidos a partir do contêiner de injeção na
primeira vez em que são necessários.

É isso que permite aos testes de integração subir a aplicação *real* e apontá-la
para um banco em memória sem substituir um único registro de serviço — e é o
mesmo mecanismo que permite a um contêiner sobrescrever qualquer coisa por
variável de ambiente.

---

## 8. O frontend

A SPA espelha a mesma separação:

```
views/        telas, sem lógica de negócio
components/   apresentação, props entram, eventos saem
stores/       Pinia — estado da aplicação e os casos de uso da interface
services/     os únicos módulos que conhecem axios e URLs
types/        o espelho, escrito à mão, do contrato da API
composables/  comportamento reutilizável (tilt 3D, formatação, dicas de regra)
```

`services/httpClient.ts` traduz toda falha do axios para um único formato
`ApiFailure`, de modo que nenhum componente lida com código de status. O
`useBusinessRules` carrega o catálogo de dicas `BR-nn`, que é como a interface
consegue *explicar* uma recusa em vez de apenas reportá-la.

A validação do lado do cliente duplica BR-01 a BR-08 de propósito: a cópia em
`ContactForm.vue` serve para retorno imediato, a cópia do servidor é a que
decide. As duas são mantidas em sintonia compartilhando os limites
(`AGENDA_LIMITS`) e renderizando os erros de campo do servidor quando chegam.

Veja [frontend.md](frontend.md) para o mapa de componentes e o sistema de
design 3D.

---

## 9. Os desenhos

| Desenho | Mostra |
| --- | --- |
| [hexagon.svg](../diagrams/hexagon.svg) | portas e adaptadores, lados condutor e conduzido (SVG puro, sem ferramenta nenhuma) |
| [layers.mmd](../diagrams/layers.mmd) | os anéis da arquitetura limpa e as referências entre projetos |
| [write-path.mmd](../diagrams/write-path.mmd) | `POST /api/contacts`, da SPA até o broker |
| [read-path.mmd](../diagrams/read-path.mmd) | `GET /api/contacts`, o lado de leitura com Dapper |
| [contact-lifecycle.mmd](../diagrams/contact-lifecycle.mmd) | a máquina de estados por trás da BR-10 |
| [data-model.mmd](../diagrams/data-model.mmd) | o modelo relacional que a migration cria |
| [deployment.mmd](../diagrams/deployment.mmd) | contêineres e portas sob `docker compose` |

Veja [diagramas.md](diagramas.md) para como renderizá-los ou exportá-los.
