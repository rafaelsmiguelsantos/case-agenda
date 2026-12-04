# Primeiros passos

> Versão em português. O original é
> [getting-started.md](../getting-started.md).

Duas formas de rodar: direto na máquina ou com Docker. Nada além disso precisa
ser instalado — o banco é um arquivo SQLite que a API cria na primeira execução,
e a mensageria vem desligada.

## Requisitos

| | Versão | Como checar |
| --- | --- | --- |
| SDK do .NET | 10.0 (a solução tem alvo `net10.0`) | `dotnet --version` |
| Node.js | 20 ou mais novo | `node --version` |
| Docker | opcional, para o caminho em contêiner | `docker --version` |

---

## Rodando localmente

Dois terminais. A API primeiro:

```powershell
dotnet run --project backend/src/Agenda.Api
```

Ela escuta em <http://localhost:5062>, cria o `agenda.db` ao lado de si, aplica
a migration e semeia os dados de demonstração. Depois a SPA:

```powershell
npm install --prefix frontend
```

```powershell
npm run dev --prefix frontend
```

Abra <http://localhost:5173> e entre com a conta semeada:

```
demo@agenda.dev / agenda123
```

O servidor de desenvolvimento do Vite faz proxy de `/api` para a API, então o
navegador só fala com uma origem e CORS nunca aparece em desenvolvimento.

| O quê | Onde |
| --- | --- |
| SPA | <http://localhost:5173> |
| API | <http://localhost:5062> |
| Swagger UI | <http://localhost:5062/swagger> |
| Saúde | <http://localhost:5062/health> |

---

## Rodando com Docker

```powershell
docker compose up --build
```

| O quê | Onde |
| --- | --- |
| SPA (nginx, faz proxy de `/api`) | <http://localhost:8080> |
| API | <http://localhost:5062> |
| Painel de gerenciamento do RabbitMQ | <http://localhost:15672> (`agenda` / `agenda`) |

O arquivo de compose **liga** a mensageria, então este é o caminho para ver os
eventos de domínio sendo efetivamente publicados: abra o painel de
gerenciamento, ligue uma fila ao exchange de tópico `agenda.events` com a
routing key `agenda.contact.*` e então adicione ou favorite um contato.

O arquivo SQLite vive no volume nomeado `agenda-data`, então os dados sobrevivem
a um `docker compose down`. Para começar limpo:

```powershell
docker compose down -v
```

---

## Testes

```powershell
dotnet test Agenda.slnx
```

```powershell
npm test --prefix frontend
```

163 testes de backend, 67 de frontend. Veja [testes.md](testes.md).

---

## Configuração

Tudo é sobrescrevível por variável de ambiente, usando `__` para o aninhamento.

| Chave | Padrão | Significado |
| --- | --- | --- |
| `ConnectionStrings__Agenda` | `Data Source=agenda.db` | o banco SQLite |
| `Database__SeedDemoData` | `true` | cria a conta de demonstração e seis contatos |
| `Jwt__SigningKey` | uma chave só de desenvolvimento | **substitua fora de desenvolvimento** |
| `Jwt__Issuer` / `Jwt__Audience` | `agenda-api` | validação do token |
| `Jwt__LifetimeMinutes` | `480` | |
| `RabbitMq__Enabled` | `false` | quando falso, usa-se um publicador nulo |
| `RabbitMq__HostName` | `localhost` | |
| `Cors__AllowedOrigins__0` | `http://localhost:5173` | a origem da SPA |

A chave de assinatura no `appsettings.json` é um valor de desenvolvimento e está
rotulada como tal no arquivo. Não é segredo e não deve ser usada em nada real —
o arquivo de compose a sobrescreve, e um ambiente de verdade deve fornecer a
sua.

---

## Recomeçando o banco do zero

```powershell
Remove-Item backend/src/Agenda.Api/agenda.db -ErrorAction SilentlyContinue
```

Ele é recriado e semeado de novo na próxima inicialização. Para acrescentar uma
migration depois de mudar o modelo:

```powershell
dotnet tool restore
```

```powershell
dotnet ef migrations add <Nome> --project backend/src/Agenda.Infrastructure --startup-project backend/src/Agenda.Api
```

---

## Para onde olhar depois

| Pergunta | Documento |
| --- | --- |
| Quais são as regras, exatamente? | [regras-de-negocio.md](regras-de-negocio.md) |
| Como isso é montado? | [arquitetura.md](arquitetura.md) + [diagramas.md](diagramas.md) |
| O que a API aceita? | [api.md](api.md) |
| Como a interface é organizada? | [frontend.md](frontend.md) |
| O que é testado, e como? | [testes.md](testes.md) |
| Por que estas escolhas? | [decisoes.md](decisoes.md) |
