# Regras de negócio

> Versão em português. O original é [business-rules.md](../business-rules.md);
> o código, os testes e as mensagens da API continuam em inglês.

Este é o contrato do domínio da Agenda. Toda regra tem um identificador
estável, `BR-nn`, que viaja até o cliente: quando a API recusa uma requisição,
ela responde com um documento de problema RFC 7807 cuja extensão `code` é esse
identificador — assim a SPA reage a uma *regra*, e não a uma frase.

```json
{
  "title": "Business rule violated",
  "status": 409,
  "detail": "You already have a contact using the e-mail 'ana.moraes@example.com'.",
  "code": "BR-04",
  "instance": "/api/contacts"
}
```

A linha "Garantida por" é o ponto de verdade de cada regra. Nada é garantido
apenas na interface: as verificações do lado do cliente existem para dar
retorno imediato, nunca para garantir a regra.

---

## O contato

### BR-01 — Nome

Um contato tem um nome, que é aparado e tem os espaços internos colapsados
antes de ser gravado. Deve ter de 3 a 120 caracteres, pode conter apenas
letras (acentos inclusive), espaços, apóstrofos, hifens e pontos, e precisa
conter pelo menos uma letra.

- `"  ana   beatriz  moraes "` é gravado como `"ana beatriz moraes"`.
- `"Jo"`, `"Ana 123"` e `"..."` são recusados.

**Garantida por** `ContactName` (objeto de valor) · também verificada por
`CreateContactCommandValidator` e no formulário.
**Reportada como** 400 com `BR-01`, ou 422 quando o validador pega primeiro.

### BR-02 — E-mail

Um contato tem um e-mail, gravado em minúsculas e aparado para que as
comparações sejam determinísticas. No máximo 254 caracteres (RFC 5321).
Precisa ter exatamente um `@` e um domínio com ponto.

**Garantida por** `EmailAddress` (objeto de valor).
**Reportada como** 400 com `BR-02`, ou 422.

### BR-03 — Telefone

Um contato tem um telefone brasileiro. Qualquer formato humano é aceito na
entrada e normalizado para dígitos; o prefixo `55` de país, quando presente, é
descartado. O que resta precisa ser:

| Dígitos | Tipo de linha | Regra extra |
| --- | --- | --- |
| 11 dígitos | Celular | o dígito após o DDD precisa ser `9` |
| 10 dígitos | Fixo | o dígito após o DDD precisa ser de `2` a `5` |

O DDD precisa estar entre 11 e 99. O tipo de linha é **derivado**, nunca
gravado, então os dois não podem divergir.

- `"+55 (11) 98765-4321"` → gravado `11987654321`, exibido `(11) 98765-4321`, Celular.
- `"11 3030-4040"` → gravado `1130304040`, exibido `(11) 3030-4040`, Fixo.

**Garantida por** `PhoneNumber` (objeto de valor).
**Reportada como** 400 com `BR-03`, ou 422.

### BR-04 — E-mail único por dono

Dois contatos vivos do mesmo dono não podem ter o mesmo e-mail. Donos
diferentes podem ter o mesmo endereço: a agenda é privada.

**Garantida por** `ContactUniquenessGuard` (caso de uso) **e** pelo índice único
filtrado `UX_Contacts_Owner_Email`, que cobre o caso concorrente em que duas
requisições passam pela verificação ao mesmo tempo.
**Reportada como** 409 com `BR-04`.

### BR-05 — Telefone único por dono

Igual à BR-04, para os dígitos normalizados do telefone.

**Garantida por** `ContactUniquenessGuard` **e** `UX_Contacts_Owner_Phone`.
**Reportada como** 409 com `BR-05`.

### BR-06 — Categoria

Um contato pertence a exatamente uma categoria: `Personal`, `Work`, `Family`,
`Supplier` ou `Other`. Persistida como inteiro, de modo que acrescentar uma
categoria depois é uma mudança retrocompatível.

**Garantida por** `Contact.EnsureCategoryIsKnown`.
**Reportada como** 400 com `BR-06`, ou 422.

### BR-07 — Data de nascimento

Opcional. Quando presente, não pode estar no futuro nem há mais de 120 anos. A
idade é calculada na leitura e nunca gravada.

**Garantida por** `Contact.EnsureBirthDateIsPlausible`.
**Reportada como** 400 com `BR-07`.

### BR-08 — Observações

Opcionais, aparadas, no máximo 500 caracteres. Observações em branco são
gravadas como `null` e não como texto vazio, para que "sem observações" tenha
uma única representação.

**Garantida por** `Contact.NormalizeNotes`.
**Reportada como** 400 com `BR-08`, ou 422.

---

## A agenda como um todo

### BR-09 — Cota de favoritos

Um dono pode manter no máximo **25** contatos favoritos. O limite é verificado
antes de favoritar, então quem chama recebe um erro claro em vez de uma
alteração pela metade. Desfavoritar nunca é bloqueado.

Excluir um contato limpa a marca de favorito (ver BR-10), o que libera uma
vaga.

**Garantida por** `FavoriteQuotaGuard` (caso de uso); o valor está em
`AgendaPolicy`.
**Reportada como** 409 com `BR-09`. A interface desabilita a estrela e explica
o motivo.

### BR-10 — A exclusão é lógica, e reversível por 30 dias

Excluir um contato grava `DeletedAtUtc` e limpa a marca de favorito; a linha
permanece no banco. Um contato excluído:

- desaparece de toda listagem e consulta, a não ser que se peça a lixeira;
- não pode ser editado nem favoritado — precisa ser restaurado antes;
- não pode ser excluído uma segunda vez;
- pode ser restaurado por **30 dias**, após os quais a restauração é recusada.

A restauração revalida BR-04, BR-05 e BR-12, porque a agenda pode ter mudado
enquanto o contato estava na lixeira.

**Garantida por** `Contact.Delete` / `Contact.Restore`, mais o filtro global de
consulta do EF Core que esconde as linhas excluídas e o predicado
`DeletedAtUtc IS NULL` nas consultas Dapper.
**Reportada como** 409 com `BR-10`, ou 404 quando o contato simplesmente não
está visível.

### BR-11 — Uma agenda por dono

Todo contato pertence a exatamente um dono. Quem chama só pode ler ou alterar
os próprios contatos. Um contato de outra pessoa é reportado como **não
encontrado**, nunca como proibido, para que ids não possam ser sondados de
fora.

**Garantida por** `Contact.IsOwnedBy` através de `OwnedContactLoader` no lado de
escrita, e pelo predicado de `OwnerId` dentro de toda consulta de leitura.
**Reportada como** 404.

### BR-12 — Cota de contatos

Um dono pode manter no máximo **1000** contatos vivos. Contatos excluídos não
contam, mas restaurar um conta — logo, a restauração é recusada quando a agenda
está cheia.

**Garantida por** `CreateContactCommandHandler` e
`RestoreContactCommandHandler`; o valor está em `AgendaPolicy`.
**Reportada como** 409 com `BR-12`.

### BR-13 — Uma atualização que não muda nada é inócua

`Contact.Update` compara cada campo com o estado atual. Quando nada mudou de
fato, a versão não é incrementada, `UpdatedAtUtc` é deixado como está e nenhum
evento `ContactUpdated` é publicado. A requisição ainda assim é bem-sucedida e
devolve o estado atual, de modo que um cliente idempotente permanece em
sincronia.

**Garantida por** `Contact.Update`.
**Reportada como** 200.

### BR-14 — Concorrência otimista

Todo contato carrega um inteiro `Version` que o EF Core trata como token de
concorrência. Se a linha mudou entre a leitura e a escrita, a atualização é
recusada em vez de sobrescrever silenciosamente a alteração de outra pessoa.

**Garantida por** o token de concorrência em `ContactConfiguration`, traduzido
por `UnitOfWork`.
**Reportada como** 409 com `BR-14`.

---

## Contas

### BR-15 — Força da senha

A senha tem de 8 a 128 caracteres e contém pelo menos uma letra e um dígito. É
validada *antes* de ser cifrada, dentro de `User.Register`, para que a regra não
possa ser contornada chamando o hasher diretamente. Apenas um hash
PBKDF2-HMAC-SHA256 é armazenado (210 000 iterações, com salt por usuário).

**Garantida por** `User.EnsurePasswordIsStrong`.
**Reportada como** 400 com `BR-15`, ou 422.

### BR-16 — Uma conta por e-mail

Os e-mails são únicos entre as contas.

**Garantida por** `RegisterUserCommandHandler` e o índice único
`UX_Users_Email`.
**Reportada como** 409 com `BR-16`.

### BR-17 — Falhas de autenticação são opacas

Um e-mail desconhecido e uma senha errada produzem exatamente a mesma resposta,
de modo que o endpoint de login não pode ser usado para descobrir quais
endereços têm conta.

**Garantida por** `LoginCommandHandler`.
**Reportada como** 401 com `auth.invalid-credentials`.

---

## Onde cada regra é testada

| Regra | Teste de unidade | Teste de integração |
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
| BR-14 | — (coberta pela configuração do EF) | — |
| BR-15 | `UserTests` | `Register_enforces_password_strength` |
| BR-16 | `AuthenticationHandlerTests` | `Register_rejects_an_email_that_is_already_taken` |
| BR-17 | `AuthenticationHandlerTests` | `Login_answers_the_same_way_for_an_unknown_account...` |
