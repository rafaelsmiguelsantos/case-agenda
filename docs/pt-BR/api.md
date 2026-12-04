# A API HTTP

> Versão em português. O original é [api.md](../api.md). Os nomes de campos,
> enums e mensagens da API são em inglês — este documento descreve o contrato,
> não o traduz.

URL base em desenvolvimento: `http://localhost:5062`. A referência interativa é
o Swagger UI em [`/swagger`](http://localhost:5062/swagger) — `/` redireciona
para lá. Tudo abaixo é gerado dos mesmos metadados, então o Swagger é a
autoridade caso os dois divirjam.

- Tipo de mídia: `application/json`; enums são serializados **como texto**.
- Datas: `BirthDate` é uma data de calendário (`yyyy-MM-dd`); os selos de
  auditoria são instantes ISO-8601 com offset.
- Erros: documentos de problema RFC 7807 com a extensão `code` contendo o
  identificador da regra de negócio. Veja
  [regras-de-negocio.md](regras-de-negocio.md).
- Autenticação: `Authorization: Bearer <token>` em tudo sob `/api/contacts`.

---

## Autenticação

### `POST /api/auth/register` — 201

```json
{ "displayName": "Ana Moraes", "email": "ana@example.com", "password": "agenda123" }
```

Responde um `AuthenticationDto`:

```json
{
  "userId": "7b1f...",
  "displayName": "Ana Moraes",
  "email": "ana@example.com",
  "accessToken": "eyJhbGciOi...",
  "expiresAtUtc": "2026-12-04T13:40:11+00:00"
}
```

| Status | Motivo |
| --- | --- |
| 409 `BR-16` | o e-mail já tem conta |
| 422 | campos ausentes ou malformados |
| 400 `BR-15` | a senha é fraca |

### `POST /api/auth/login` — 200

```json
{ "email": "demo@agenda.dev", "password": "agenda123" }
```

Mesmo corpo do registro. Senha errada e endereço desconhecido dão **o mesmo**
401 (BR-17).

### `GET /api/auth/me` — 200

Devolve `{ "userId": "...", "email": "..." }` para o token do portador. A SPA
chama isso na inicialização para decidir se um token guardado ainda vale.

---

## Contatos

Todos exigem token, e todos são restritos ao seu dono: um contato de outra
pessoa é **404**, nunca 403 (BR-11).

### `GET /api/contacts` — 200

| Parâmetro | Tipo | Padrão | Observações |
| --- | --- | --- | --- |
| `search` | texto | — | texto livre sobre nome, e-mail e dígitos do telefone |
| `category` | `Personal`\|`Work`\|`Family`\|`Supplier`\|`Other` | — | |
| `onlyFavorites` | booleano | — | |
| `deletedOnly` | booleano | `false` | a lixeira (BR-10) |
| `sortBy` | `Name`\|`Email`\|`CreatedAt`\|`UpdatedAt` | `Name` | |
| `descending` | booleano | `false` | |
| `page` | inteiro | `1` | |
| `pageSize` | inteiro | `10` | no máximo 100 |

```json
{
  "items": [ { "...": "ContactDto" } ],
  "page": 1,
  "pageSize": 10,
  "totalItems": 6,
  "totalPages": 1,
  "hasPrevious": false,
  "hasNext": false
}
```

### `GET /api/contacts/stats` — 200

Uma única ida ao banco com Dapper por trás do painel:

```json
{
  "totalContacts": 6,
  "favorites": 2,
  "mobiles": 4,
  "landlines": 2,
  "birthdaysThisMonth": 1,
  "deletedRecoverable": 0,
  "byCategory": [ { "category": 1, "categoryName": "Personal", "count": 3 } ],
  "remainingQuota": 994
}
```

### `GET /api/contacts/{id}` — 200

`?includeDeleted=true` também procura na lixeira. Fora disso, um contato
excluído é 404, exatamente como um que nunca existiu.

### `POST /api/contacts` — 201

```json
{
  "name": "Ana Beatriz Moraes",
  "email": "ana.moraes@example.com",
  "phone": "(11) 98765-4321",
  "category": "Work",
  "birthDate": "1991-04-12",
  "notes": "Met at the conference.",
  "isFavorite": true
}
```

`phone` aceita qualquer máscara humana e é normalizado para dígitos (BR-03).
`birthDate` e `notes` são opcionais. Devolve o `ContactDto` gravado e um
cabeçalho `Location`.

```json
{
  "id": "e21c...",
  "name": "Ana Beatriz Moraes",
  "initials": "AM",
  "email": "ana.moraes@example.com",
  "phone": "11987654321",
  "phoneFormatted": "(11) 98765-4321",
  "phoneLineType": "Mobile",
  "category": 2,
  "categoryName": "Work",
  "birthDate": "1991-04-12",
  "age": 35,
  "notes": "Met at the conference.",
  "isFavorite": true,
  "createdAtUtc": "2026-12-03T13:40:11.512+00:00",
  "updatedAtUtc": "2026-12-03T13:40:11.512+00:00"
}
```

`initials`, `phoneFormatted`, `phoneLineType`, `categoryName` e `age` são
**derivados**, nunca gravados — o servidor os calcula para que todo cliente
mostre a mesma coisa. Nulos são sempre escritos, de modo que um campo nunca
desaparece silenciosamente do formato.

| Status | Motivo |
| --- | --- |
| 400 `BR-01`…`BR-08` | um valor isolado é inválido |
| 409 `BR-04` / `BR-05` | e-mail ou telefone já usado por este dono |
| 409 `BR-09` | criado como favorito com a cota já cheia |
| 409 `BR-12` | a cota de 1000 contatos está cheia |
| 422 | validação de campo, com `errors` por campo |

### `PUT /api/contacts/{id}` — 200

Substitui `name`, `email`, `phone`, `category`, `birthDate` e `notes`. A marca
de favorito **não** faz parte disso — ela tem endpoint próprio, para que
favoritar um contato não possa sobrescrever por acidente uma edição feita em
outra aba. Uma atualização que não muda nada é aceita e não muda nada (BR-13).

### `PATCH /api/contacts/{id}/favorite` — 200

```json
{ "isFavorite": true }
```

409 `BR-09` quando a cota de 25 favoritos está cheia. Desfavoritar nunca é
recusado.

### `DELETE /api/contacts/{id}` — 204

Exclusão lógica: a linha fica, `DeletedAtUtc` é selado e a marca de favorito é
limpa. 409 `BR-10` se já estiver excluído.

### `POST /api/contacts/{id}/restore` — 200

Traz um contato de volta dentro de 30 dias, revalidando BR-04, BR-05 e BR-12,
porque a agenda pode ter mudado enquanto ele estava na lixeira.

---

## Saúde

| Endpoint | Para que serve |
| --- | --- |
| `GET /health` | o processo está no ar e o banco responde |

---

## Experimentando pelo terminal

```powershell
$token = (Invoke-RestMethod -Uri http://localhost:5062/api/auth/login -Method Post -ContentType application/json -Body '{"email":"demo@agenda.dev","password":"agenda123"}').accessToken
```

```powershell
Invoke-RestMethod -Uri http://localhost:5062/api/contacts -Headers @{ Authorization = "Bearer $token" } | ConvertTo-Json -Depth 5
```

A conta de demonstração semeada é `demo@agenda.dev` / `agenda123`, criada
somente quando `Database:SeedDemoData` é `true` (é, em desenvolvimento; e nunca
nos testes).
