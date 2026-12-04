# Business rules

*English · [Português](pt-BR/regras-de-negocio.md)*

This is the contract of the Agenda domain. Every rule has a stable identifier,
`BR-nn`, which travels all the way to the client: when the API refuses a
request it answers with an RFC 7807 problem document whose `code` extension is
that identifier, so the SPA can react to a *rule* rather than to a sentence.

```json
{
  "title": "Business rule violated",
  "status": 409,
  "detail": "You already have a contact using the e-mail 'ana.moraes@example.com'.",
  "code": "BR-04",
  "instance": "/api/contacts"
}
```

The "Enforced by" column is the point of truth for each rule. Nothing is
enforced only in the UI: client side checks exist for feedback, never for
safety.

---

## The contact

### BR-01 — Name

A contact has one name, which is trimmed and has its inner whitespace collapsed
before it is stored. It must be 3 to 120 characters long, may contain only
letters (accents included), spaces, apostrophes, hyphens and dots, and must
contain at least one letter.

- `"  ana   beatriz  moraes "` is stored as `"ana beatriz moraes"`.
- `"Jo"`, `"Ana 123"`, `"..."` are rejected.

**Enforced by** `ContactName` (value object) · also checked by
`CreateContactCommandValidator` and in the form.
**Reported as** 400 with `BR-01`, or 422 when the validator catches it first.

### BR-02 — E-mail

A contact has one e-mail address, stored lower-cased and trimmed so comparisons
are deterministic. At most 254 characters (RFC 5321). It must have exactly one
`@` and a dotted domain.

**Enforced by** `EmailAddress` (value object).
**Reported as** 400 with `BR-02`, or 422.

### BR-03 — Phone

A contact has one Brazilian phone number. Any human format is accepted on the
way in and normalised to digits; an optional `55` country prefix is dropped.
What remains must be:

| Length | Line type | Extra rule |
| --- | --- | --- |
| 11 digits | Mobile | the digit after the area code must be `9` |
| 10 digits | Landline | the digit after the area code must be `2`–`5` |

The area code must be between 11 and 99. The line type is **derived**, never
stored, so the two can never disagree.

- `"+55 (11) 98765-4321"` → stored `11987654321`, displayed `(11) 98765-4321`, Mobile.
- `"11 3030-4040"` → stored `1130304040`, displayed `(11) 3030-4040`, Landline.

**Enforced by** `PhoneNumber` (value object).
**Reported as** 400 with `BR-03`, or 422.

### BR-04 — E-mail is unique per owner

Two live contacts of the same owner may not share an e-mail address. Different
owners may both have the same address: the agenda is private.

**Enforced by** `ContactUniquenessGuard` (use case) **and** the filtered unique
index `UX_Contacts_Owner_Email`, which covers the concurrent case where two
requests pass the check at the same time.
**Reported as** 409 with `BR-04`.

### BR-05 — Phone is unique per owner

Same as BR-04, for the normalised phone digits.

**Enforced by** `ContactUniquenessGuard` **and** `UX_Contacts_Owner_Phone`.
**Reported as** 409 with `BR-05`.

### BR-06 — Category

A contact belongs to exactly one category: `Personal`, `Work`, `Family`,
`Supplier` or `Other`. Persisted as an integer, so adding a category later is a
backwards compatible change.

**Enforced by** `Contact.EnsureCategoryIsKnown`.
**Reported as** 400 with `BR-06`, or 422.

### BR-07 — Birth date

Optional. When present it may not be in the future and may not be more than 120
years ago. Age is computed from it on read and never stored.

**Enforced by** `Contact.EnsureBirthDateIsPlausible`.
**Reported as** 400 with `BR-07`.

### BR-08 — Notes

Optional, trimmed, at most 500 characters. Blank notes are stored as `null`
rather than as an empty string, so "no notes" has one representation.

**Enforced by** `Contact.NormalizeNotes`.
**Reported as** 400 with `BR-08`, or 422.

---

## The agenda as a whole

### BR-09 — Favourite quota

An owner may keep at most **25** favourite contacts. The limit is checked
before a contact is starred, so the caller gets one clear error instead of a
half applied change. Unstarring is never blocked.

Deleting a contact clears its favourite flag (see BR-10), which frees a slot.

**Enforced by** `FavoriteQuotaGuard` (use case), value in `AgendaPolicy`.
**Reported as** 409 with `BR-09`. The UI disables the star and says why.

### BR-10 — Deletion is logical, and reversible for 30 days

Deleting a contact sets `DeletedAtUtc` and clears the favourite flag; the row
stays in the database. A deleted contact:

- disappears from every list and lookup, unless the caller asks for the bin;
- cannot be edited or starred — it has to be restored first;
- cannot be deleted a second time;
- can be restored for **30 days**, after which the restore is refused.

Restoring re-checks BR-04, BR-05 and BR-12, because the agenda may have changed
while the contact sat in the bin.

**Enforced by** `Contact.Delete` / `Contact.Restore`, plus the EF Core global
query filter that hides deleted rows and the `DeletedAtUtc IS NULL` predicate
in the Dapper queries.
**Reported as** 409 with `BR-10`, or 404 when the contact is simply not visible.

### BR-11 — One agenda per owner

Every contact belongs to exactly one owner. A caller may only read or change
their own contacts. A contact that belongs to somebody else is reported as
**not found**, never as forbidden, so ids cannot be probed by an outsider.

**Enforced by** `Contact.IsOwnedBy` through `OwnedContactLoader` on the write
side, and by the `OwnerId` predicate inside every read query.
**Reported as** 404.

### BR-12 — Contact quota

An owner may keep at most **1000** live contacts. Deleted contacts do not
count, but restoring one does, so a restore is refused when the agenda is full.

**Enforced by** `CreateContactCommandHandler` and `RestoreContactCommandHandler`,
value in `AgendaPolicy`.
**Reported as** 409 with `BR-12`.

### BR-13 — An update that changes nothing is a no-op

`Contact.Update` compares every field against the current state. When nothing
actually changed, the version is not bumped, `UpdatedAtUtc` is left alone and no
`ContactUpdated` event is published. The request still succeeds and returns the
current state, so an idempotent client stays in sync.

**Enforced by** `Contact.Update`.
**Reported as** 200.

### BR-14 — Optimistic concurrency

Every contact carries an integer `Version` which EF Core treats as a
concurrency token. If the row changed between read and write, the update is
refused rather than silently overwriting somebody else's change.

**Enforced by** the concurrency token in `ContactConfiguration`, translated by
`UnitOfWork`.
**Reported as** 409 with `BR-14`.

---

## Accounts

### BR-15 — Password strength

A password is 8 to 128 characters and contains at least one letter and one
digit. It is validated *before* it is hashed, inside `User.Register`, so the
rule cannot be skipped by calling the hasher directly. Only a PBKDF2-HMAC-SHA256
hash is stored (210 000 iterations, per-user salt).

**Enforced by** `User.EnsurePasswordIsStrong`.
**Reported as** 400 with `BR-15`, or 422.

### BR-16 — One account per e-mail

E-mail addresses are unique across accounts.

**Enforced by** `RegisterUserCommandHandler` and the unique index `UX_Users_Email`.
**Reported as** 409 with `BR-16`.

### BR-17 — Authentication failures are opaque

An unknown e-mail and a wrong password produce exactly the same answer, so the
login endpoint cannot be used to find out which addresses have accounts.

**Enforced by** `LoginCommandHandler`.
**Reported as** 401 with `auth.invalid-credentials`.

---

## Where each rule is tested

| Rule | Unit test | Integration test |
| --- | --- | --- |
| BR-01 | `ContactNameTests` | `Reports_field_level_validation_errors_as_422` |
| BR-02 | `EmailAddressTests` | idem |
| BR-03 | `PhoneNumberTests`, `ContactForm.spec.ts` | `Full_lifecycle_of_a_contact` |
| BR-04 | `CreateContactCommandHandlerTests` | `Rejects_a_duplicated_email_with_409_and_the_rule_code` |
| BR-05 | `CreateContactCommandHandlerTests` | `Rejects_a_duplicated_phone_with_409_and_the_rule_code` |
| BR-06 | `ContactTests` | — |
| BR-07 | `ContactTests` | `Reports_a_domain_rule_that_validation_cannot_express_as_400` |
| BR-08 | `ContactTests` | — |
| BR-09 | `ContactLifecycleHandlerTests`, `ContactCard.spec.ts` | — |
| BR-10 | `ContactTests`, `ContactLifecycleHandlerTests` | `Full_lifecycle_of_a_contact`, `A_deleted_contact_cannot_be_deleted_twice` |
| BR-11 | `UpdateContactCommandHandlerTests` | `One_owner_cannot_see_or_touch_another_owners_contact` |
| BR-12 | `CreateContactCommandHandlerTests`, `ContactLifecycleHandlerTests` | — |
| BR-13 | `ContactTests` | `An_update_that_changes_nothing_is_accepted...` |
| BR-14 | — (covered by the EF configuration) | — |
| BR-15 | `UserTests` | `Register_enforces_password_strength` |
| BR-16 | `AuthenticationHandlerTests` | `Register_rejects_an_email_that_is_already_taken` |
| BR-17 | `AuthenticationHandlerTests` | `Login_answers_the_same_way_for_an_unknown_account...` |
