# The HTTP API

*English · [Português](pt-BR/api.md)*

Base URL in development: `http://localhost:5062`. The interactive reference is
Swagger UI at [`/swagger`](http://localhost:5062/swagger) — `/` redirects there.
Everything below is generated from the same metadata, so Swagger is the
authority if the two ever disagree.

- Media type: `application/json`, enums are serialised **as strings**.
- Dates: `BirthDate` is a calendar date (`yyyy-MM-dd`), audit stamps are
  ISO-8601 instants with an offset.
- Errors: RFC 7807 problem documents with a `code` extension holding the
  business rule id. See [business-rules.md](business-rules.md).
- Authentication: `Authorization: Bearer <token>` on everything under
  `/api/contacts`.

---

## Authentication

### `POST /api/auth/register` — 201

```json
{ "displayName": "Ana Moraes", "email": "ana@example.com", "password": "agenda123" }
```

Answers an `AuthenticationDto`:

```json
{
  "userId": "7b1f...",
  "displayName": "Ana Moraes",
  "email": "ana@example.com",
  "accessToken": "eyJhbGciOi...",
  "expiresAtUtc": "2026-12-04T13:40:11+00:00"
}
```

| Status | Why |
| --- | --- |
| 409 `BR-16` | the e-mail already has an account |
| 422 | missing or malformed fields |
| 400 `BR-15` | the password is too weak |

### `POST /api/auth/login` — 200

```json
{ "email": "demo@agenda.dev", "password": "agenda123" }
```

Same body as register. A wrong password and an unknown address give the **same**
401 (BR-17).

### `GET /api/auth/me` — 200

Echoes `{ "userId": "...", "email": "..." }` for the bearer token. The SPA calls
it on boot to decide whether a stored token is still good.

---

## Contacts

All of these require a token, and all of them are scoped to its owner: a
contact belonging to somebody else is **404**, never 403 (BR-11).

### `GET /api/contacts` — 200

| Query | Type | Default | Notes |
| --- | --- | --- | --- |
| `search` | string | — | free text over name, e-mail and phone digits |
| `category` | `Personal`\|`Work`\|`Family`\|`Supplier`\|`Other` | — | |
| `onlyFavorites` | bool | — | |
| `deletedOnly` | bool | `false` | the recycle bin (BR-10) |
| `sortBy` | `Name`\|`Email`\|`CreatedAt`\|`UpdatedAt` | `Name` | |
| `descending` | bool | `false` | |
| `page` | int | `1` | |
| `pageSize` | int | `10` | at most 100 |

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

One Dapper round trip behind the dashboard:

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

`?includeDeleted=true` also looks in the bin. Otherwise a deleted contact is
404, exactly like one that never existed.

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

`phone` accepts any human mask and is normalised to digits (BR-03). `birthDate`
and `notes` are optional. Returns the stored `ContactDto` and a `Location`
header.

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

`initials`, `phoneFormatted`, `phoneLineType`, `categoryName` and `age` are
**derived**, never stored — the server computes them so that every client shows
the same thing. Nulls are always written, so a field never silently disappears
from the shape.

| Status | Why |
| --- | --- |
| 400 `BR-01`…`BR-08` | a single value is invalid |
| 409 `BR-04` / `BR-05` | e-mail or phone already used by this owner |
| 409 `BR-09` | created as favourite with the quota already full |
| 409 `BR-12` | the 1000 contact quota is full |
| 422 | field level validation, with `errors` per field |

### `PUT /api/contacts/{id}` — 200

Replaces `name`, `email`, `phone`, `category`, `birthDate` and `notes`. The
favourite flag is **not** part of it — it has its own endpoint, so starring a
contact cannot accidentally overwrite an edit made in another tab. An update
that changes nothing is accepted and changes nothing (BR-13).

### `PATCH /api/contacts/{id}/favorite` — 200

```json
{ "isFavorite": true }
```

409 `BR-09` when the 25 favourite quota is full. Unstarring is never refused.

### `DELETE /api/contacts/{id}` — 204

Logical deletion: the row stays, `DeletedAtUtc` is stamped and the favourite
flag is cleared. 409 `BR-10` if it is already deleted.

### `POST /api/contacts/{id}/restore` — 200

Brings a contact back within 30 days, re-checking BR-04, BR-05 and BR-12
because the agenda may have changed while it sat in the bin.

---

## Health

| Endpoint | Purpose |
| --- | --- |
| `GET /health` | the process is up and the database answers |

---

## Trying it from the shell

```powershell
$token = (Invoke-RestMethod -Uri http://localhost:5062/api/auth/login -Method Post -ContentType application/json -Body '{"email":"demo@agenda.dev","password":"agenda123"}').accessToken
```

```powershell
Invoke-RestMethod -Uri http://localhost:5062/api/contacts -Headers @{ Authorization = "Bearer $token" } | ConvertTo-Json -Depth 5
```

The seeded demo account is `demo@agenda.dev` / `agenda123`, created only when
`Database:SeedDemoData` is `true` (it is in development, and never in tests).
