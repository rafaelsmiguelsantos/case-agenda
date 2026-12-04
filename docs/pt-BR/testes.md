# Testes

> Versão em português. O original é [testing.md](../testing.md). Os nomes de
> testes e de arquivos continuam em inglês, como o código.

```
backend    163 testes   dotnet test
frontend    67 testes   npm test
```

Nada é simulado que não precise ser. A suíte é rápida o bastante (poucos
segundos de ponta a ponta) para valer a pena rodar a cada gravação.

---

## O formato da suíte

| Projeto | Quantos | O que prova | O que usa |
| --- | --- | --- | --- |
| `Agenda.Domain.Tests` | 87 | as regras de negócio, isoladas | nada — sem DI, sem banco |
| `Agenda.Application.Tests` | 51 | os casos de uso orquestram corretamente | dublês em memória + NSubstitute |
| `Agenda.Api.IntegrationTests` | 25 | a aplicação real sobre HTTP real | `WebApplicationFactory` + SQLite em memória |
| `frontend` (Vitest) | 60 | componentes, stores, serviços, composables | jsdom + `@vue/test-utils` |

A pirâmide é deliberada: as regras são testadas onde vivem, então cada regra
ganha um teste barato e exaustivo — e os testes lentos são gastos na fiação que
os testes de unidade não conseguem ver.

---

## Testes de domínio

Puros, parametrizados e sem graça, o que é exatamente o objetivo:

```csharp
[Theory]
[InlineData("+55 (11) 98765-4321", "11987654321", PhoneLineType.Mobile)]
[InlineData("11 3030-4040", "1130304040", PhoneLineType.Landline)]
public void Accepts_any_human_format(string input, string digits, PhoneLineType type)
```

O tempo é injetado, nunca lido: toda regra que depende do "agora" recebe o
instante como argumento, então `AgeOn`, a regra da data no futuro e a janela de
restauração de 30 dias são testadas em datas fixas, e não no dia que for hoje.

### Testes de arquitetura

`ArchitectureTests` está na suíte porque uma regra de camadas que só existe em
um documento apodrece. Ele lê as referências do assembly compilado e afirma que
`Agenda.Domain` não referencia **nenhum** assembly `Agenda.*` nem EF Core,
ASP.NET Core, Dapper, RabbitMQ, AutoMapper, FluentValidation, MediatR ou
`System.IdentityModel`. A versão no nível de aplicação afirma o mesmo sobre
`Agenda.Infrastructure`. Acrescentar o `using` errado fica vermelho na hora.

---

## Testes de aplicação

Os handlers são exercitados contra dublês escritos à mão, e não contra um
framework de mock, sempre que o estado importa — `FakeClock`, `FakeCurrentUser`
e um repositório de contatos em memória. O `NSubstitute` é usado só onde um
teste precisa afirmar que uma chamada aconteceu (por exemplo, que o
`IEventPublisher` foi alcançado depois do commit).

`TestMapper.Create(IClock)` monta a configuração real do AutoMapper, então um
profile quebrado falha aqui em vez de em tempo de execução; os
`MappingConfigurationTests` também rodam o próprio
`AssertConfigurationIsValid()` do AutoMapper.

`ValidationBehaviorTests` cobre o pipeline em si: que todo validador daquela
requisição roda, que todas as falhas voltam juntas em uma única
`InputValidationException`, e que uma requisição válida chega intocada ao
handler.

---

## Testes de integração

`AgendaApiFactory` sobe o `Program` **real** — o contêiner de DI real, os
middlewares reais, os controllers reais, os adaptadores reais de EF Core e
Dapper. Só duas coisas mudam, e as duas por configuração, não por substituição
de serviço:

```csharp
"ConnectionStrings:Agenda" = $"Data Source=agenda-tests-{Guid.NewGuid()};Mode=Memory;Cache=Shared"
"Database:SeedDemoData"    = "false"
```

Uma `SqliteConnection` de manutenção é mantida aberta por toda a vida da
fixture, porque um banco SQLite em memória com cache compartilhado existe
exatamente enquanto houver uma conexão aberta. Cada classe de teste recebe seu
próprio nome de banco, então as classes não veem as linhas umas das outras.

Isso só é possível porque a raiz de composição resolve a configuração de forma
tardia. A primeira tentativa substituía serviços e brigava com o contêiner;
fazer `AddInfrastructure`, `AddJwtAuthentication` e `AddSpaCors` resolverem suas
opções a partir do contêiner consertou treze testes que falhavam **e** deixou a
fiação de produção melhor do que estava.

`CreateOwnerClientAsync` registra uma conta nova e devolve um `HttpClient` já
com o token do portador anexado, o que é o que torna baratos de escrever os
testes de posse (BR-11):

```csharp
var ana = await Factory.CreateOwnerClientAsync();
var bruno = await Factory.CreateOwnerClientAsync();
// Bruno recebe 404 para o contato de Ana — não 403.
```

`ApiSurfaceTests` guarda o contrato em si: que `/` redireciona para o Swagger,
que o documento OpenAPI é servido, que os endpoints de saúde respondem e que uma
chamada anônima a uma rota protegida é 401.

---

## Testes de frontend

Vitest com jsdom. `src/tests/setup.ts` fornece polyfills de `matchMedia` e
`ResizeObserver`, de que os overlays do PrimeVue e a verificação de movimento
reduzido precisam e o jsdom não oferece.

O que está coberto:

| Área | Exemplos |
| --- | --- |
| Serviços | o `httpClient` transformando um erro do axios em um único `ApiFailure`, inclusive erros de campo 422 |
| Stores | a paginação, os filtros e o favorito otimista da store de contatos; o ciclo de vida do token na store de autenticação |
| Componentes | o `ContactCard` renderizando um contato com e sem data de nascimento, o espelho de BR-01…BR-08 no `ContactForm`, o `FavoriteToggle` desabilitado na cota |
| Composables | a saída de datas e telefones do `useFormatting`, o transform do `useTilt` e sua desistência sob movimento reduzido |

Três destes existem porque pegaram bugs reais:

- `ContactCard.spec.ts` afirma que um contato sem data de nascimento não
  renderiza linha de idade alguma. Foi escrito depois de a interface mostrar
  `— · undefined years old`: a API estava omitindo campos nulos, então
  `birthDate` chegava como `undefined` em vez de `null`.
- `useFormatting.spec.ts` afirma que `1991-04-12` é formatado como dia 12. Foi
  escrito depois de os aniversários andarem um dia: a data era interpretada como
  `1991-04-12T00:00:00Z` e então renderizada em UTC-3. Uma data de calendário
  não é um instante.
- `TiltCard.spec.ts` afirma que a placa congela enquanto o ponteiro está
  pressionado e que o invólucro que carrega os controles fica fora do próprio
  plano Z. Foi escrito depois de todo botão em um cartão 3D parar de responder
  ao mouse no Chrome: sob uma perspectiva, um elemento empurrado no eixo Z é
  pintado longe da sua caixa de layout, então o apertar e o soltar caíam em
  elementos diferentes e o clique nunca era entregue. O jsdom não tem teste de
  clique, então a spec fixa a regra que foi quebrada, não o sintoma.

---

## Como rodar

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
