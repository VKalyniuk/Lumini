# 028 - One concurrency rule for every entity

- **Status:** Implemented
- **Tier:** 2
- **Services:** BuildingBlocks (every service through it)
- **Architecture docs:** docs/Architecture/09-Persistence-and-CQRS.md,
  docs/Architecture/08-Testing-Strategy.md, docs/Architecture/11-Authentication-and-Authorization.md

Tier 2. The change is small in code, but it adds a rule to `CLAUDE.md` and changes what every
service answers for one kind of failed commit. It changes no published SDK contract and no
persistence shape.

## Problem

How Lumini handles two writers racing for the same data is half a rule:

- **The translation is shared.** `UnitOfWork.CommitAsync`
  (`BuildingBlocks.Infrastructure/Persistence/UnitOfWork.cs`) is the one commit for commands and
  messages. It turns `DbUpdateConcurrencyException` (a stale concurrency token) and a
  foreign-key violation (SQL state 23503) into `ConcurrencyConflictException`.
  `ResponseDecorator` answers that with 409 "reload and try again".
- **A duplicate key (23505) is deliberately not translated** and answers an opaque 500. The
  reasoning, from spec 008 (item 19) and doc 09, is that "a duplicate key more often means a bug
  than a race". The test `CommitUnitOfWorkBehavior_WhenTheCommitViolatesAUniqueKey_LetsTheExceptionThrough`
  pins it. Yet most of the duplicate keys the docs name are races, not bugs:
  - two concurrent adds of the same membership, or assignments of the same role (doc 09);
  - two first password-reset requests for one address colliding on the primary key (doc 11).
  - Spec 027 adds another: two first overrides of one email template kind at one organization.
- **Whether an entity has a concurrency token, or the last write wins, is decided entity by
  entity, with no stated default:**
  - `User` has `Version`;
  - `Invitation` and `PasswordReset` use their token hash;
  - `Organization`, `Role` and `EmailTemplate` are last-write-wins, each
    recorded where it was decided (doc 05, doc 10, doc 09).

  A new entity has nothing to follow, and each spec re-decides it (spec 027, OQ4).

## Outcome

1. **`CLAUDE.md` states the rule**, under *Architecture principles*, as one bullet:
   - **Concurrent writes: the last write wins by default.** An aggregate carries a concurrency
     token only when a rule it enforces is decided from more than its own row - a set it owns, or
     a one-time token - and the spec that adds it says so.
   - **Every lost race at commit answers 409 "reload and try again".** A lost race is a stale
     token, a reference removed in between, or a duplicate key.
   - **A handler checks what it can first.** It checks the uniqueness and the references it knows
     about before it stages, so that the usual case gets a 409 that names the problem. The
     commit-time 409 covers only the race between the check and the commit.
2. **A duplicate key at commit is a lost race.**
   - `UnitOfWork.SaveChangesAsync` translates a `DbUpdateException` whose inner
     `PostgresException` has SQL state 23505 (`PostgresErrorCodes.UniqueViolation`) into
     `ConcurrencyConflictException`, as it already does for 23503.
   - A command answers 409 with `ConcurrencyConflictException.DefaultMessage`.
   - A message is retried, as on any failure. Its handler sees the winner's row on the next
     attempt.
3. **A duplicate key that is really a bug stays visible.**
   - The unit of work logs the translation at `Warning`, naming the constraint
     (`PostgresException.ConstraintName`) and the table.
   - A handler that forgot its check shows up in the logs as a stream of these warnings, not as a
     client error that nobody looks at.
4. **Any other database failure is unchanged.** A check violation, a not-null violation, or a
   connection failure still surfaces as it is and answers 500.
5. **What each existing entity does is unchanged, and now follows the rule:**
   - `User.Version`, `Invitation`'s and `PasswordReset`'s token hashes stay. Each guards a rule
     decided from more than one row, or a one-time token.
   - The last-write-wins entities stay last-write-wins.
6. **The comments that promise a 500 are rewritten.** `Access.Application/Users/Create.cs` and
   `Registration.EnsureEmailIsFreeAsync` say an index reached at commit "is reported as an opaque
   500". It is now the generic 409. The checks stay, because they give the specific message.

## Out of scope

- **Adding a concurrency token to any entity.** No entity changes how it races.
- **Retrying a lost race as an update** inside the handler.
- **Specific messages per constraint** ("that address is taken"). The handlers' own checks give
  those; the commit-time translation stays generic.
- **Other databases.** The translation reads PostgreSQL SQL states, as the 23503 one does.

## Contracts

None. The HTTP answer for a duplicate key at commit changes from 500 to 409, with the body every
409 from `ConcurrencyConflictException` already has. The BFF passes service statuses through
(doc 05). `POST /auth/forgot-password` answers 204 to every status but 400 and no answer, so
nothing there changes.

## Domain

No aggregate, invariant, domain event or migration changes.

`ConcurrencyConflictException` (`BuildingBlocks.Domain/Exceptions/`) keeps its shape. Its
summary already says "somebody else changed the same thing ... and the commit lost", which now
covers a duplicate key too.

## Acceptance

```
Kmg.Lumini.BuildingBlocks.Infrastructure.UnitTests
- CommitUnitOfWorkBehavior_WhenTheCommitViolatesAUniqueKey_ThrowsConcurrencyConflict
      (replaces CommitUnitOfWorkBehavior_WhenTheCommitViolatesAUniqueKey_LetsTheExceptionThrough)
- CommitUnitOfWorkBehavior_WhenTheCommitViolatesAUniqueKey_LogsTheConstraintAtWarning
- CommitUnitOfWorkBehavior_WhenTheCommitViolatesACheckConstraint_LetsTheExceptionThrough
- CommitUnitOfWorkBehavior_WhenTheCommitViolatesAUniqueKey_RemovesNothing
- (existing) Consume_WhenTheHandlerThrows_SendsTheMessageToTheRetryQueue - the bus retries any
  failure, the translated one included, so no message-side test is added

Kmg.Lumini.BuildingBlocks.Api.UnitTests
- (existing) the ResponseDecorator test that maps ConcurrencyConflictException to 409 - unchanged
```

Checked by running, not by unit tests:

- Two concurrent `POST /api/users/{id}/memberships` for the same application, sent together from
  a script under the AppHost: one answers 2xx, the other 409, not 500.
  **Not run** (2026-10-13): it needs a signed-in administrator, which this session did not have.
  The translation itself is covered by the unit tests above.

## Plan

Two task commits: the translation in BuildingBlocks, then the rule and the comments that
promised a 500. The architecture docs (08, 09, 11) change at close-out.

- **Flags:** no migration; no published SDK contract changes; no deployment order. Every service
  picks the translation up with its next build, through BuildingBlocks.

## Tasks

- [x] 1. BuildingBlocks.Infrastructure: a duplicate key at commit is a lost race (409), logged at
  `Warning` with its constraint and table.
  - `UnitOfWork.SaveChangesAsync` takes the logger; the class remarks say what is translated.
  Tests (BuildingBlocks.Infrastructure.UnitTests):
  - `CommitUnitOfWorkBehavior_WhenTheCommitViolatesAUniqueKey_ThrowsConcurrencyConflict`
    (replaces `..._LetsTheExceptionThrough`)
  - `CommitUnitOfWorkBehavior_WhenTheCommitViolatesAUniqueKey_LogsTheConstraintAtWarning`
  - `CommitUnitOfWorkBehavior_WhenTheCommitViolatesACheckConstraint_LetsTheExceptionThrough`
  - `CommitUnitOfWorkBehavior_WhenTheCommitViolatesAUniqueKey_RemovesNothing`
- [x] 2. `CLAUDE.md`: the concurrency rule under *Architecture principles*; the comments in
  `Access.Application/Users/Create.cs` and `Registration.EnsureEmailIsFreeAsync` that promise a
  500 say 409.
  - No test: a rule and two comments.

## Open questions

1. **The rule's wording in `CLAUDE.md`.** The draft wording is under Outcome 1. `CLAUDE.md` is
   prescriptive, so this is the text future specs will be held to. Is it right, and is
   *Architecture principles* the place for it, or *Conventions*?
   **Answer (2026-10-13):** the wording under Outcome 1, under *Architecture principles*.
2. **Log level for a translated duplicate key.** The draft logs at `Warning`, so a bug does not
   hide as a client error. A real race is expected and harmless. Is `Warning` right, or should it
   be `Information`, with bugs found by the 409 rate instead?
   **Answer (2026-10-13):** `Warning`.
3. **Spec 027 depends on this.** The draft has 028 merged before 027 is implemented: 027's
   branch is rebased on `main` once 028 is in. Agreed, or should 027's plan carry this change
   instead?
   **Answer (2026-10-13):** 028 merges first; 027's branch is rebased on `main` after it.
